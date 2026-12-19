using System.Text.Json.Serialization;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.RecurringTransactions.Shared;

namespace SmartPocket.Features.RecurringTransactions.Preview
{
    public class RecurringTransactionPreviewRequest : IRecurrencePatternFields
    {
        /// <summary>
        /// La regla que se está editando: sus ocurrencias guardadas ocupan su fecha y cuentan para el
        /// fin. Null al crear.
        /// </summary>
        public int? RecurringTransactionId { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter<RecurrenceFrequency>))]
        public RecurrenceFrequency Frequency { get; set; }
        public int Interval { get; set; } = 1;

        /// <summary>
        /// Días de la semana: 0 = domingo ... 6 = sábado.
        /// </summary>
        public List<DayOfWeek> DaysOfWeek { get; set; } = [];
        public List<int> DaysOfMonth { get; set; } = [];
        /// <summary>
        /// "Comienza el" ("Fecha" en la frecuencia única).
        /// </summary>
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public int? OccurrenceCount { get; set; }
    }
}
