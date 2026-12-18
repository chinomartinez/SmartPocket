using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Errors;

namespace SmartPocket.Features.RecurringTransactions.Cancel
{
    /// <summary>
    /// Cancelar la regla: procesa hoy y fija la fecha de cancelación en hoy. Lo guardado, también lo
    /// resuelto por adelantado, se conserva, y las Vencidas se pueden seguir resolviendo (H9, C10).
    /// Solo se cancela una regla Activa (ticket 12).
    /// </summary>
    public class RecurringTransactionCancelCommandHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IValidator<RecurringTransactionCancelCommand> _validator;
        private readonly DueOccurrenceProcessor _dueOccurrenceProcessor;
        private readonly UserClock _userClock;

        public RecurringTransactionCancelCommandHandler(
            ISmartPocketContext smartPocketContext,
            IValidator<RecurringTransactionCancelCommand> validator,
            DueOccurrenceProcessor dueOccurrenceProcessor,
            UserClock userClock)
        {
            _smartPocketContext = smartPocketContext;
            _validator = validator;
            _dueOccurrenceProcessor = dueOccurrenceProcessor;
            _userClock = userClock;
        }

        public async Task<ErrorDetailList> Cancel(
            RecurringTransactionCancelCommand command,
            CancellationToken cancellationToken)
        {
            var validation = await _validator.ValidateCommand(command, cancellationToken);
            if (validation.IsNotValid) return validation.Errors;

            var today = _userClock.Today();

            await using var dbTransaction = await _smartPocketContext.BeginTransactionAsync(cancellationToken);

            var rule = await _smartPocketContext.Query<RecurringTransaction>()
                .FirstAsync(x => x.Id == command.RecurringTransactionId, cancellationToken);

            var stored = await _smartPocketContext.GetStoredTimeline(rule.Id, cancellationToken);

            if (rule.GetStatus(stored, today) != RecurringTransactionStatus.Active)
            {
                return new ErrorDetailList(new ErrorDetail("Solo se puede cancelar una regla activa.")
                {
                    PropertyName = nameof(RecurringTransactionCancelCommand.RecurringTransactionId),
                });
            }

            // Los vencimientos ya llegados que faltaban, también el de hoy, se guardan antes de cortar.
            await _dueOccurrenceProcessor.AddDueOccurrences(rule, today, cancellationToken);

            rule.Cancel(today);

            await _smartPocketContext.SaveChangesAsync(cancellationToken);
            await dbTransaction.CommitAsync(cancellationToken);

            return ErrorDetailList.Empty;
        }
    }
}
