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
        /// Cancelada si tiene fecha de cancelación. Si no, se calcula con la línea de tiempo: Activa si
        /// le queda alguna Programada o Pendiente; si no, Finalizada (C7).
        /// </summary>
        [JsonConverter(typeof(JsonStringEnumConverter<RecurringTransactionStatus>))]
        public RecurringTransactionStatus Status { get; set; }

        /// <summary>
        /// Fecha de cancelación; null si la regla no está cancelada.
        /// </summary>
        public DateOnly? CancelledOn { get; set; }

        /// <summary>
        /// Próxima ocurrencia: la Pendiente de hoy o la Programada más cercana desde hoy; nunca una
        /// Vencida. null si no le queda ninguna desde hoy: Finalizada, con solo Vencidas o Cancelada
        /// (salvo la Pendiente de hoy si se canceló el día de un vencimiento).
        /// </summary>
        public DateOnly? NextOccurrenceDate { get; set; }

        /// <summary>
        /// Cantidad de Vencidas: Pendientes con fecha anterior a hoy.
        /// </summary>
        public int OverdueCount { get; set; }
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
