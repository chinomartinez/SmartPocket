using SmartPocket.Features.Currencies;
using SmartPocket.Features.RecurringTransactions.Get;
using SmartPocket.Features.RecurringTransactions.Shared;

namespace SmartPocket.Features.Dashboard.UpcomingRules
{
    /// <summary>
    /// Fila del widget de próximos del dashboard: una regla Activa con lo de hoy sin resolver o lo
    /// próximo Programado, y su cantidad de Vencidas.
    /// </summary>
    public class UpcomingRuleDTO
    {
        public int RecurringTransactionId { get; set; }
        public string Description { get; set; } = default!;
        /// <summary>
        /// Sale de la categoría.
        /// </summary>
        public bool IsIncome { get; set; }
        public decimal PlannedAmount { get; set; }
        public CurrencyItemDTO Currency { get; set; } = default!;
        public RecurringTransactionAccountDTO Account { get; set; } = default!;
        public RecurringTransactionCategoryDTO Category { get; set; } = default!;

        /// <summary>
        /// Cantidad de Vencidas: Pendientes con fecha anterior a hoy.
        /// </summary>
        public int OverdueCount { get; set; }

        /// <summary>
        /// La Pendiente de hoy o la Programada más cercana. null si a la regla solo le quedan Vencidas
        /// (un pago único vencido, o una regla cuyo fin ya pasó con el último sin pagar).
        /// </summary>
        public OccurrenceItemDTO? NextOccurrence { get; set; }
    }
}
