using SmartPocket.Features.Reports.Shared;

namespace SmartPocket.Features.Reports.Breakdown
{
    public class ReportBreakdownRequest
    {
        /// <summary>
        /// Las cuentas elegidas, todas de la misma moneda.
        /// </summary>
        public List<int> AccountIds { get; set; } = [];

        public ReportGrouping Grouping { get; set; }

        /// <summary>
        /// El primer día del mes o del año, como lo devuelve la evolución.
        /// </summary>
        public DateOnly PeriodStart { get; set; }

        /// <summary>
        /// El tipo: ingresos o gastos.
        /// </summary>
        public bool IsIncome { get; set; }
    }
}
