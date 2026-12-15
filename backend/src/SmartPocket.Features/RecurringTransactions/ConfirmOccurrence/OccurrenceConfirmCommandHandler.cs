using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Errors;

namespace SmartPocket.Features.RecurringTransactions.ConfirmOccurrence
{
    /// <summary>
    /// Confirmar una ocurrencia: crea la transacción del pago real y la deja Confirmada (manual).
    /// Una Programada se guarda en ese momento con la copia de la plantilla, ya Confirmada (H20).
    /// </summary>
    public class OccurrenceConfirmCommandHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IValidator<OccurrenceConfirmCommand> _validator;
        private readonly UserClock _userClock;

        public OccurrenceConfirmCommandHandler(
            ISmartPocketContext smartPocketContext,
            IValidator<OccurrenceConfirmCommand> validator,
            UserClock userClock)
        {
            _smartPocketContext = smartPocketContext;
            _validator = validator;
            _userClock = userClock;
        }

        public async Task<ErrorDetailList> Confirm(OccurrenceConfirmCommand command, CancellationToken cancellationToken)
        {
            var validation = await _validator.ValidateCommand(command, cancellationToken);
            if (validation.IsNotValid) return validation.Errors;

            var occurrence = await _smartPocketContext.Query<RecurringTransactionOccurrence>()
                .FirstOrDefaultAsync(x => x.RecurringTransactionId == command.RecurringTransactionId
                    && x.DueDate == command.DueDate, cancellationToken);

            if (occurrence is null)
            {
                // Una Programada: se guarda ahora con la copia de la plantilla (H20).
                var rule = await _smartPocketContext.Query<RecurringTransaction>()
                    .FirstAsync(x => x.Id == command.RecurringTransactionId, cancellationToken);

                if (!rule.IsScheduled(command.DueDate, _userClock.Today()))
                    return DueDateError($"El {command.DueDate:dd/MM/yyyy} no es un vencimiento que se pueda confirmar.");

                occurrence = rule.CreateScheduledOccurrence(command.DueDate, _userClock.Today());
                _smartPocketContext.AddEntity(occurrence);
            }
            else if (occurrence.Status != OccurrenceStatus.Pending)
            {
                return DueDateError(occurrence.Status == OccurrenceStatus.Confirmed
                    ? "Esta ocurrencia ya está confirmada."
                    : "Esta ocurrencia no se puede confirmar.");
            }

            // La categoría se cambia solo por una del mismo tipo que la de la copia (H26).
            var categoryTypes = await _smartPocketContext.Query<Category>()
                .Where(x => x.Id == command.CategoryId || x.Id == occurrence.CategoryId)
                .ToDictionaryAsync(x => x.Id, x => x.IsIncome, cancellationToken);

            var isIncome = categoryTypes[command.CategoryId];

            if (categoryTypes.TryGetValue(occurrence.CategoryId, out var copyIsIncome) && copyIsIncome != isIncome)
            {
                return new ErrorDetailList(new ErrorDetail("La categoría debe ser del mismo tipo (ingreso o gasto) que la de la regla.")
                {
                    PropertyName = nameof(OccurrenceConfirmCommand.CategoryId),
                });
            }

            var transaction = Transaction.CreateAsRecurringTransaction(
                accountId: command.AccountId,
                categoryId: command.CategoryId,
                amount: command.Amount,
                effectiveDate: command.PaymentDate,
                isIncome: isIncome,
                description: command.Description);

            occurrence.Confirm(transaction);

            await _smartPocketContext.SaveChangesAsync(cancellationToken);

            return ErrorDetailList.Empty;
        }

        private static ErrorDetailList DueDateError(string message)
        {
            return new ErrorDetailList(new ErrorDetail(message)
            {
                PropertyName = nameof(OccurrenceConfirmCommand.DueDate),
            });
        }
    }
}
