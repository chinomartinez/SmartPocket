using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Errors;

namespace SmartPocket.Features.RecurringTransactions.UpdateOccurrenceTransaction
{
    /// <summary>
    /// Editar la transacción de una Confirmada: corrige el pago real. La copia de la plantilla y el
    /// vencimiento no cambian (H25).
    /// </summary>
    public class OccurrenceTransactionUpdateCommandHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IValidator<OccurrenceTransactionUpdateCommand> _validator;

        public OccurrenceTransactionUpdateCommandHandler(
            ISmartPocketContext smartPocketContext,
            IValidator<OccurrenceTransactionUpdateCommand> validator)
        {
            _smartPocketContext = smartPocketContext;
            _validator = validator;
        }

        public async Task<ErrorDetailList> Update(OccurrenceTransactionUpdateCommand command, CancellationToken cancellationToken)
        {
            var validation = await _validator.ValidateCommand(command, cancellationToken);
            if (validation.IsNotValid) return validation.Errors;

            var occurrence = await _smartPocketContext.Query<RecurringTransactionOccurrence>()
                .Include(x => x.Transaction)
                .FirstOrDefaultAsync(
                    x => x.RecurringTransactionId == command.RecurringTransactionId && x.DueDate == command.DueDate,
                    cancellationToken);

            // Solo una Confirmada tiene pago para editar. Una Programada no tiene fila.
            if (occurrence is not { Status: OccurrenceStatus.Confirmed, Transaction: not null })
                return DueDateError("Solo se puede editar el pago de una ocurrencia confirmada.");

            // La categoría se cambia solo por una del mismo tipo que la de la copia (H26).
            var (isIncome, matchesCopy) = await _smartPocketContext.GetPaymentCategoryType(
                occurrence.CategoryId, command.CategoryId, cancellationToken);

            if (!matchesCopy)
            {
                return new ErrorDetailList(new ErrorDetail("La categoría debe ser del mismo tipo (ingreso o gasto) que la de la regla.")
                {
                    PropertyName = nameof(OccurrenceTransactionUpdateCommand.CategoryId),
                });
            }

            occurrence.UpdateTransaction(
                accountId: command.AccountId,
                categoryId: command.CategoryId,
                amount: command.Amount,
                paymentDate: command.PaymentDate,
                isIncome: isIncome,
                description: command.Description);

            await _smartPocketContext.SaveChangesAsync(cancellationToken);

            return ErrorDetailList.Empty;
        }

        private static ErrorDetailList DueDateError(string message)
        {
            return new ErrorDetailList(new ErrorDetail(message)
            {
                PropertyName = nameof(OccurrenceTransactionUpdateCommand.DueDate),
            });
        }
    }
}
