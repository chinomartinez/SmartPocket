using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.RecurringTransactions.Get;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Persistence;

namespace SmartPocket.Features.RecurringTransactions.Detail
{
    /// <summary>
    /// Detalle de una regla: sus datos, sus Vencidas, sus próximas fechas y la cantidad de pagos
    /// registrados.
    /// </summary>
    public class RecurringTransactionDetailQueryHandler : IHandler
    {
        /// <summary>
        /// Cuántas ocurrencias desde hoy se muestran siempre en las próximas fechas.
        /// </summary>
        private const int NextOccurrencesCount = 5;

        private readonly ISmartPocketContext _smartPocketContext;
        private readonly UserClock _userClock;

        public RecurringTransactionDetailQueryHandler(
            ISmartPocketContext smartPocketContext,
            UserClock userClock)
        {
            _smartPocketContext = smartPocketContext;
            _userClock = userClock;
        }

        /// <returns>null si la regla no existe.</returns>
        public async Task<RecurringTransactionDetailDTO?> TryGet(int id, CancellationToken cancellationToken)
        {
            var today = _userClock.Today();

            var rules = _smartPocketContext.Query<RecurringTransaction>().Where(x => x.Id == id);

            var rule = await rules.SelectTimelineRows().FirstOrDefaultAsync(cancellationToken);
            if (rule is null) return null;

            var autoConfirm = await rules.Select(x => x.AutoConfirm).FirstAsync(cancellationToken);

            // Las guardadas de la línea de tiempo que se muestran: las Vencidas y las de hoy en adelante.
            // Las resueltas anteriores a hoy son el historial, pero con "Después de N veces" también se
            // traen, porque cuentan para el fin.
            var stored = await _smartPocketContext.Query<RecurringTransactionOccurrence>()
                .Where(x => x.RecurringTransactionId == id
                    && (x.Status == OccurrenceStatus.Pending
                        || x.DueDate >= today
                        || x.RecurringTransaction.OccurrenceCount != null))
                .SelectStoredRows()
                .ToListAsync(cancellationToken);

            var registeredPaymentCount = await _smartPocketContext.Query<RecurringTransactionOccurrence>()
                .CountAsync(x => x.RecurringTransactionId == id && x.Status == OccurrenceStatus.Confirmed, cancellationToken);

            var storedTimeline = stored.Select(x => x.ToTimelineOccurrence()).ToList();
            var storedByDate = stored.ToDictionary(x => x.DueDate);
            var timeline = RecurrenceTimeline.Build(rule.Pattern, storedTimeline, today);

            OccurrenceItemDTO ToItem(TimelineOccurrence occurrence) =>
                OccurrenceRows.ToItem(rule, occurrence, storedByDate.GetValueOrDefault(occurrence.DueDate), today);

            var detail = RecurringTransactionGetDTOMapper.ToRuleDTO<RecurringTransactionDetailDTO>(
                rule,
                RecurrenceTimeline.Summarize(rule.Pattern, storedTimeline, today));

            detail.AutoConfirm = autoConfirm;
            detail.RegisteredPaymentCount = registeredPaymentCount;
            detail.Overdue = timeline
                .TakeWhile(x => x.DueDate < today)
                .Where(x => x.Status == OccurrenceStatus.Pending)
                .Select(ToItem)
                .ToList();
            detail.NextOccurrences = SelectNextOccurrences(timeline, stored, today)
                .Select(ToItem)
                .ToList();

            return detail;
        }

        /// <summary>
        /// Las primeras 5 desde hoy y, después, solo las guardadas (resueltas por adelantado) hasta la
        /// última. Sin fin, la línea de tiempo no termina: se corta en la última guardada.
        /// </summary>
        private static IEnumerable<TimelineOccurrence> SelectNextOccurrences(
            IEnumerable<TimelineOccurrence> timeline,
            List<StoredOccurrenceRow> stored,
            DateOnly today)
        {
            var lastStoredDate = stored
                .Where(x => x.DueDate >= today)
                .Select(x => (DateOnly?)x.DueDate)
                .Max();

            return timeline
                .SkipWhile(x => x.DueDate < today)
                .Select((occurrence, index) => (Occurrence: occurrence, Index: index))
                .TakeWhile(x => x.Index < NextOccurrencesCount || x.Occurrence.DueDate <= lastStoredDate)
                .Where(x => x.Index < NextOccurrencesCount || x.Occurrence.Status != OccurrenceStatus.Scheduled)
                .Select(x => x.Occurrence);
        }
    }
}
