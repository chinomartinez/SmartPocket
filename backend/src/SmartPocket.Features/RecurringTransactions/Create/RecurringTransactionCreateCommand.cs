using System.Text.Json.Serialization;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.RecurringTransactions.Shared;

namespace SmartPocket.Features.RecurringTransactions.Create
{
    public class RecurringTransactionCreateCommand : IRecurrencePatternFields
    {
        public int AccountId { get; set; }
        public int CategoryId { get; set; }
        public string Description { get; set; } = default!;
        public decimal PlannedAmount { get; set; }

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
        /// <summary>
        /// Confirmación automática: el vencimiento se confirma solo ese día (H19).
        /// </summary>
        public bool AutoConfirm { get; set; }
    }
}
