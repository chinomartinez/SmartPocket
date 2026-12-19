using System.Text.Json.Serialization;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Currencies;
using SmartPocket.Features.RecurringTransactions.Get;

namespace SmartPocket.Features.RecurringTransactions.Shared
{
    /// <summary>
    /// Ocurrencia de Próximos y del detalle de la regla. Se identifica por regla + vencimiento: las
    /// Programadas no tienen id.
    /// </summary>
    public class OccurrenceItemDTO
    {
        public int RecurringTransactionId { get; set; }
        public DateOnly DueDate { get; set; }
        [JsonConverter(typeof(JsonStringEnumConverter<OccurrenceStatus>))]
        public OccurrenceStatus Status { get; set; }
        /// <summary>
        /// Quién la confirmó, en una Confirmada: sello "Confirmada automáticamente".
        /// </summary>
        [JsonConverter(typeof(JsonStringEnumConverter<OccurrenceConfirmedBy>))]
        public OccurrenceConfirmedBy? ConfirmedBy { get; set; }
        /// <summary>
        /// Marca "No se pudo confirmar automáticamente" (H21): solo en una Pendiente o Vencida, porque
        /// confirmarla u omitirla la quita.
        /// </summary>
        public bool AutoConfirmFailed { get; set; }
        /// <summary>
        /// Fecha de pago de la transacción, en una Confirmada: precarga el diálogo de editarla.
        /// </summary>
        public DateOnly? PaymentDate { get; set; }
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
