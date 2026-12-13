using System.Text.Json.Serialization;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Currencies;
using SmartPocket.Features.Shared.Icons;
using SmartPocket.SharedKernel.DTOs;

namespace SmartPocket.Features.RecurringTransactions.Get
{
    public class RecurringTransactionGetDTO : BaseDTO<int>
    {
        public string Description { get; set; } = default!;
        /// <summary>
        /// Sale de la categoría: la regla no guarda el tipo.
        /// </summary>
        public bool IsIncome { get; set; }
        public decimal PlannedAmount { get; set; }
        [JsonConverter(typeof(JsonStringEnumConverter<RecurrenceFrequency>))]
        public RecurrenceFrequency Frequency { get; set; }
        public int Interval { get; set; }

        /// <summary>
        /// Días de la semana: 0 = domingo ... 6 = sábado.
        /// </summary>
        public List<DayOfWeek> DaysOfWeek { get; set; } = [];
        public List<int> DaysOfMonth { get; set; } = [];
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public int? OccurrenceCount { get; set; }

        /// <summary>
        /// Próximo vencimiento; null si la transacción recurrente ya no tiene ocurrencias.
        /// </summary>
        public DateOnly? NextDueDate { get; set; }
        public CurrencyItemDTO Currency { get; set; } = default!;
        public RecurringTransactionAccountDTO Account { get; set; } = default!;
        public RecurringTransactionCategoryDTO Category { get; set; } = default!;
    }

    public class RecurringTransactionAccountDTO
    {
        public int Id { get; set; }
        public string Name { get; set; } = default!;
        public IconDTO Icon { get; set; } = default!;
    }

    public class RecurringTransactionCategoryDTO
    {
        public int Id { get; set; }
        public string Name { get; set; } = default!;
        public IconDTO Icon { get; set; } = default!;
    }
}
