namespace SmartPocket.Features.RecurringTransactions.Upcoming
{
    /// <summary>
    /// Filtros de Próximos. El período siempre empieza hoy; solo se elige hasta cuándo.
    /// </summary>
    public class RecurringTransactionUpcomingRequest
    {
        /// <summary>
        /// Último día del período (incluido).
        /// </summary>
        public DateOnly To { get; set; }

        /// <summary>
        /// null: ingresos y gastos.
        /// </summary>
        public bool? IsIncome { get; set; }

        public int? AccountId { get; set; }

        public int? CategoryId { get; set; }

        /// <summary>
        /// Texto a buscar en la descripción, sin distinguir mayúsculas.
        /// </summary>
        public string? Search { get; set; }
    }
}
