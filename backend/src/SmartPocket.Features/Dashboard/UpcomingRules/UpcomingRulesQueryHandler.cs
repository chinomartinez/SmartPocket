using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.Currencies;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Persistence;

namespace SmartPocket.Features.Dashboard.UpcomingRules
{
    /// <summary>
    /// Widget de próximos del dashboard: hasta 5 reglas Activas de la cuenta, cada una con lo de hoy
    /// sin resolver o lo próximo Programado y su cantidad de Vencidas, ordenadas por fecha. Las que
    /// solo tienen Vencidas van al final.
    /// </summary>
    public class UpcomingRulesQueryHandler : IHandler
    {
        /// <summary>
        /// Cuántas reglas muestra el widget, como mucho.
        /// </summary>
        private const int MaxRules = 5;

        private readonly ISmartPocketContext _smartPocketContext;
        private readonly UserClock _userClock;

        public UpcomingRulesQueryHandler(
            ISmartPocketContext smartPocketContext,
            UserClock userClock)
        {
            _smartPocketContext = smartPocketContext;
            _userClock = userClock;
        }

        public async Task<List<UpcomingRuleDTO>> Get(int accountId, CancellationToken cancellationToken)
        {
            var today = _userClock.Today();

            var rules = await _smartPocketContext.Query<RecurringTransaction>()
                .SelectTimelineRows()
                .ToListAsync(cancellationToken);

            // Las guardadas que cambian el estado de la regla, su próxima ocurrencia y sus Vencidas,
            // como en el listado de reglas.
            var storedByRule = (await _smartPocketContext.Query<RecurringTransactionOccurrence>()
                    .Where(x => x.Status == OccurrenceStatus.Pending
                        || x.DueDate >= today
                        || x.RecurringTransaction.OccurrenceCount != null)
                    .SelectStoredRows()
                    .ToListAsync(cancellationToken))
                .ToLookup(x => x.RecurringTransactionId);

            return rules
                .Select(rule => ToRow(rule, storedByRule[rule.Id].ToList(), today))
                .OfType<UpcomingRuleDTO>()
                // La cuenta que muestra la fila: la de su ocurrencia (la de la regla en una Programada,
                // la de la copia en una Pendiente) o, sin ocurrencia, la de la regla.
                .Where(x => (x.NextOccurrence?.Account.Id ?? x.Account.Id) == accountId)
                // Por fecha, y al final las que solo tienen Vencidas: no tienen fecha por venir y no
                // pueden tapar lo que viene.
                .OrderBy(x => x.NextOccurrence is null)
                .ThenBy(x => x.NextOccurrence?.DueDate)
                .ThenBy(x => x.Description)
                .ThenBy(x => x.RecurringTransactionId)
                .Take(MaxRules)
                .ToList();
        }

        /// <summary>
        /// La fila de una regla Activa; null si está Cancelada o Finalizada, que son estados de fin.
        /// </summary>
        private static UpcomingRuleDTO? ToRow(
            RuleTimelineRow rule,
            List<StoredOccurrenceRow> stored,
            DateOnly today)
        {
            var storedTimeline = stored.Select(x => x.ToTimelineOccurrence()).ToList();
            var summary = rule.Summarize(storedTimeline, today);

            if (summary.Status != RecurringTransactionStatus.Active)
                return null;

            // Lo de hoy sin resolver o lo próximo Programado: las Vencidas solo se cuentan.
            var next = rule.BuildTimeline(storedTimeline, today)
                .FirstOrDefault(x => x.DueDate >= today
                    && x.Status is OccurrenceStatus.Scheduled or OccurrenceStatus.Pending);

            var template = rule.Template;

            return new UpcomingRuleDTO
            {
                RecurringTransactionId = rule.Id,
                Description = template.Description,
                IsIncome = template.IsIncome,
                PlannedAmount = template.Amount,
                Currency = CurrencyItemDTOMapper.GetByCode(template.CurrencyCode),
                Account = template.ToAccountDTO(),
                Category = template.ToCategoryDTO(),
                OverdueCount = summary.OverdueCount,
                NextOccurrence = next is null
                    ? null
                    : OccurrenceRows.ToItem(rule, next, stored.SingleOrDefault(x => x.DueDate == next.DueDate), today),
            };
        }
    }
}
