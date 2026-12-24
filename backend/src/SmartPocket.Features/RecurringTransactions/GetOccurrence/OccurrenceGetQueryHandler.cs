using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Persistence;

namespace SmartPocket.Features.RecurringTransactions.GetOccurrence
{
    /// <summary>
    /// Una ocurrencia guardada, identificada por regla + vencimiento (ADR-0004), esté o no en el
    /// período del historial. La usa el detalle de la regla para abrir el diálogo del pago desde la URL.
    /// </summary>
    public class OccurrenceGetQueryHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly UserClock _userClock;

        public OccurrenceGetQueryHandler(ISmartPocketContext smartPocketContext, UserClock userClock)
        {
            _smartPocketContext = smartPocketContext;
            _userClock = userClock;
        }

        /// <returns>null si la regla no existe o no tiene una ocurrencia guardada en esa fecha.</returns>
        public async Task<OccurrenceItemDTO?> TryGet(
            int recurringTransactionId,
            DateOnly dueDate,
            CancellationToken cancellationToken)
        {
            var stored = await _smartPocketContext.Query<RecurringTransactionOccurrence>()
                .Where(x => x.RecurringTransactionId == recurringTransactionId && x.DueDate == dueDate)
                .SelectStoredRows()
                .FirstOrDefaultAsync(cancellationToken);

            if (stored is null) return null;

            var rule = await _smartPocketContext.Query<RecurringTransaction>()
                .Where(x => x.Id == recurringTransactionId)
                .SelectTimelineRows()
                .FirstAsync(cancellationToken);

            // La línea de tiempo dice si la fecha sigue en el calendario de la regla (C10).
            var today = _userClock.Today();
            var storedTimeline = await _smartPocketContext.GetStoredTimeline(recurringTransactionId, cancellationToken);
            var occurrence = rule.BuildTimeline(storedTimeline, today).First(x => x.DueDate == dueDate);

            return OccurrenceRows.ToItem(rule, occurrence, stored, today);
        }
    }
}
