using System.Text.Json.Serialization;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.RecurringTransactions.Shared;

namespace SmartPocket.Features.RecurringTransactions.Create
{
    public class RecurringTransactionCreateCommand : IRecurrencePatternFields
    {
        public int AccountId { get; set; }
        public int CategoryId { get; set; }
        public bool IsIncome { get; set; }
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
        public DateOnly FirstDueDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public int? OccurrenceCount { get; set; }
    }
}
