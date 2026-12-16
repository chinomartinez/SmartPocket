using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Errors;

namespace SmartPocket.Features.RecurringTransactions.SkipOccurrence
{
    /// <summary>
    /// Omitir una ocurrencia: queda Omitida, sin transacción. Una Programada se guarda en ese
    /// momento con la copia de la plantilla (H20); una Confirmada pierde su pago (C5).
    /// </summary>
    public class OccurrenceSkipCommandHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IValidator<OccurrenceSkipCommand> _validator;
        private readonly UserClock _userClock;

        public OccurrenceSkipCommandHandler(
            ISmartPocketContext smartPocketContext,
            IValidator<OccurrenceSkipCommand> validator,
            UserClock userClock)
        {
            _smartPocketContext = smartPocketContext;
            _validator = validator;
            _userClock = userClock;
        }

        public async Task<ErrorDetailList> Skip(OccurrenceSkipCommand command, CancellationToken cancellationToken)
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
                    return DueDateError($"El {command.DueDate:dd/MM/yyyy} no es un vencimiento que se pueda omitir.");

                occurrence = rule.CreateScheduledOccurrence(command.DueDate, _userClock.Today());
                _smartPocketContext.AddEntity(occurrence);
            }
            else if (occurrence.Status == OccurrenceStatus.Skipped)
            {
                return DueDateError("Esta ocurrencia ya está omitida.");
            }
            else if (occurrence.TransactionId is { } transactionId)
            {
                // Una Confirmada: se borra el pago (soft delete) antes de omitirla (C5).
                var transaction = await _smartPocketContext.Query<Transaction>()
                    .FirstOrDefaultAsync(x => x.Id == transactionId, cancellationToken);

                if (transaction is not null)
                    _smartPocketContext.DeleteEntity(transaction);
            }

            occurrence.Skip();

            await _smartPocketContext.SaveChangesAsync(cancellationToken);

            return ErrorDetailList.Empty;
        }

        private static ErrorDetailList DueDateError(string message)
        {
            return new ErrorDetailList(new ErrorDetail(message)
            {
                PropertyName = nameof(OccurrenceSkipCommand.DueDate),
            });
        }
    }
}
