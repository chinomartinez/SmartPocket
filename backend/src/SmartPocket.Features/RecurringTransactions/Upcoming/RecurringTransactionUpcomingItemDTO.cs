using System.Text.Json.Serialization;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Currencies;
using SmartPocket.Features.RecurringTransactions.Get;

namespace SmartPocket.Features.RecurringTransactions.Upcoming
{
    /// <summary>
    /// Ocurrencia de Próximos. Se identifica por regla + vencimiento: las Programadas no tienen id.
    /// </summary>
    public class RecurringTransactionUpcomingItemDTO
    {
        public int RecurringTransactionId { get; set; }
        public DateOnly DueDate { get; set; }
        [JsonConverter(typeof(JsonStringEnumConverter<OccurrenceStatus>))]
        public OccurrenceStatus Status { get; set; }
        public string Description { get; set; } = default!;
        /// <summary>
        /// Sale de la categoría.
        /// </summary>
        public bool IsIncome { get; set; }
        /// <summary>
        /// Monto real si está Confirmada; si no, el planificado.
        /// </summary>
        public decimal Amount { get; set; }
        public CurrencyItemDTO Currency { get; set; } = default!;
        public RecurringTransactionAccountDTO Account { get; set; } = default!;
        public RecurringTransactionCategoryDTO Category { get; set; } = default!;
        /// <summary>
        /// Una Confirmada u Omitida por adelantado que la regla ya no genera: al deshacerla, desaparece
        /// en vez de volver a Programada. La pantalla lo avisa antes (C10).
        /// </summary>
        public bool DisappearsOnUndo { get; set; }
    }
}
