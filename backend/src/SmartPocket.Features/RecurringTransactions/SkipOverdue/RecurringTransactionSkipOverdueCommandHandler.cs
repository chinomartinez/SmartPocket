using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Errors;

namespace SmartPocket.Features.RecurringTransactions.SkipOverdue
{
    /// <summary>
    /// Omitir todas las vencidas: pasa a Omitida todas las Pendientes de la regla con fecha anterior
    /// a hoy. Ninguna tiene transacción, así que no cambia saldos.
    /// </summary>
    public class RecurringTransactionSkipOverdueCommandHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IValidator<RecurringTransactionSkipOverdueCommand> _validator;
        private readonly UserClock _userClock;

        public RecurringTransactionSkipOverdueCommandHandler(
            ISmartPocketContext smartPocketContext,
            IValidator<RecurringTransactionSkipOverdueCommand> validator,
            UserClock userClock)
        {
            _smartPocketContext = smartPocketContext;
            _validator = validator;
            _userClock = userClock;
        }

        public async Task<ErrorDetailList> SkipOverdue(
            RecurringTransactionSkipOverdueCommand command,
            CancellationToken cancellationToken)
        {
            var validation = await _validator.ValidateCommand(command, cancellationToken);
            if (validation.IsNotValid) return validation.Errors;

            var today = _userClock.Today();

            var overdue = await _smartPocketContext.Query<RecurringTransactionOccurrence>()
                .Where(x => x.RecurringTransactionId == command.RecurringTransactionId
                    && x.Status == OccurrenceStatus.Pending
                    && x.DueDate < today)
                .ToListAsync(cancellationToken);

            foreach (var occurrence in overdue)
                occurrence.Skip();

            await _smartPocketContext.SaveChangesAsync(cancellationToken);

            return ErrorDetailList.Empty;
        }
    }
}
