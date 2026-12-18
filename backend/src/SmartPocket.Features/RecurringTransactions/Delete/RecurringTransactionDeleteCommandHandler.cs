using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Errors;

namespace SmartPocket.Features.RecurringTransactions.Delete
{
    /// <summary>
    /// Eliminar una regla: soft delete. Sus ocurrencias, también las Pendientes y Vencidas, quedan
    /// guardadas pero ocultas con la regla (filtro de la ocurrencia), así cada una conserva su
    /// <c>TransactionId</c> como registro de dónde vino el pago (H27). Los pagos se conservan como
    /// transacciones manuales o se eliminan también, según elija el usuario.
    /// </summary>
    public class RecurringTransactionDeleteCommandHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IValidator<RecurringTransactionDeleteCommand> _validator;

        public RecurringTransactionDeleteCommandHandler(
            ISmartPocketContext smartPocketContext,
            IValidator<RecurringTransactionDeleteCommand> validator)
        {
            _smartPocketContext = smartPocketContext;
            _validator = validator;
        }

        public async Task<ErrorDetailList> Delete(
            RecurringTransactionDeleteCommand command,
            CancellationToken cancellationToken)
        {
            var validation = await _validator.ValidateCommand(command, cancellationToken);
            if (validation.IsNotValid) return validation.Errors;

            await using var dbTransaction = await _smartPocketContext.BeginTransactionAsync(cancellationToken);

            // Los pagos de la regla. Las ocurrencias no se cargan: quedan como están, ocultas con la regla.
            var payments = await _smartPocketContext.Query<Transaction>()
                .Where(transaction => _smartPocketContext.Query<RecurringTransactionOccurrence>()
                    .Any(x => x.RecurringTransactionId == command.RecurringTransactionId
                        && x.TransactionId == transaction.Id))
                .ToListAsync(cancellationToken);

            foreach (var payment in payments)
            {
                if (command.DeleteTransactions)
                    _smartPocketContext.DeleteEntity(payment);
                else
                    payment.ConvertToManualEntry();
            }

            var rule = await _smartPocketContext.Query<RecurringTransaction>()
                .FirstAsync(x => x.Id == command.RecurringTransactionId, cancellationToken);

            _smartPocketContext.DeleteEntity(rule);

            await _smartPocketContext.SaveChangesAsync(cancellationToken);
            await dbTransaction.CommitAsync(cancellationToken);

            return ErrorDetailList.Empty;
        }
    }
}
