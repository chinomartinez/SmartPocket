using FluentValidation;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Errors;

namespace SmartPocket.Features.RecurringTransactions.UndoOccurrence
{
    /// <summary>
    /// Deshacer una Confirmada u Omitida. Una Confirmada pierde su pago (soft delete). Si el
    /// vencimiento ya llegó, vuelve a Pendiente y conserva su fila y su copia. Si no llegó, se borra
    /// la fila: vuelve a ser Programada o, si la regla ya no genera esa fecha, desaparece (H36, C10).
    /// </summary>
    public class OccurrenceUndoCommandHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IValidator<OccurrenceUndoCommand> _validator;
        private readonly UserClock _userClock;

        public OccurrenceUndoCommandHandler(
            ISmartPocketContext smartPocketContext,
            IValidator<OccurrenceUndoCommand> validator,
            UserClock userClock)
        {
            _smartPocketContext = smartPocketContext;
            _validator = validator;
            _userClock = userClock;
        }

        public async Task<ErrorDetailList> Undo(OccurrenceUndoCommand command, CancellationToken cancellationToken)
        {
            var validation = await _validator.ValidateCommand(command, cancellationToken);
            if (validation.IsNotValid) return validation.Errors;

            var occurrence = await _smartPocketContext.FindStoredOccurrence(
                command.RecurringTransactionId, command.DueDate, cancellationToken);

            if (occurrence is null or { Status: OccurrenceStatus.Pending })
                return DueDateError("Solo se puede deshacer una ocurrencia confirmada u omitida.");

            var releasedTransactionId = occurrence.Undo();
            await _smartPocketContext.DeleteReleasedTransaction(releasedTransactionId, cancellationToken);

            // Si no llegó, se borra la fila: la fecha vuelve a ser Programada o, si la regla ya no la
            // genera, desaparece (C10). El día del vencimiento el job la procesa normalmente.
            if (occurrence.DueDate > _userClock.Today())
                _smartPocketContext.DeleteEntity(occurrence);

            await _smartPocketContext.SaveChangesAsync(cancellationToken);

            return ErrorDetailList.Empty;
        }

        private static ErrorDetailList DueDateError(string message)
        {
            return new ErrorDetailList(new ErrorDetail(message)
            {
                PropertyName = nameof(OccurrenceUndoCommand.DueDate),
            });
        }
    }
}
