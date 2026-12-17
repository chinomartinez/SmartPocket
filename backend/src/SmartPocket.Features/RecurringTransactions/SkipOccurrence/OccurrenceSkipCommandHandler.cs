using FluentValidation;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.RecurringTransactions.Shared;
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

            var occurrence = await _smartPocketContext.FindOrStoreScheduledOccurrence(
                command.RecurringTransactionId, command.DueDate, _userClock.Today(), cancellationToken);

            if (occurrence is null)
                return DueDateError($"El {command.DueDate:dd/MM/yyyy} no es un vencimiento que se pueda omitir.");

            if (occurrence.Status == OccurrenceStatus.Skipped)
                return DueDateError("Esta ocurrencia ya está omitida.");

            // Una Confirmada suelta su pago, que se borra (soft delete, C5).
            var releasedTransactionId = occurrence.Skip();
            await _smartPocketContext.DeleteReleasedTransaction(releasedTransactionId, cancellationToken);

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
