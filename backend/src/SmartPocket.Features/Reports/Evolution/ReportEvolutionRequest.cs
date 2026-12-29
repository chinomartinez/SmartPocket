using SmartPocket.Features.Reports.Shared;

namespace SmartPocket.Features.Reports.Evolution
{
    public class ReportEvolutionRequest
    {
        /// <summary>
        /// Las cuentas elegidas, todas de la misma moneda.
        /// </summary>
        public List<int> AccountIds { get; set; } = [];

        public ReportGrouping Grouping { get; set; }

        /// <summary>
        /// El grupo del desglose elegido, o null para ver todas las transacciones.
        /// </summary>
        public ReportGroup? Group { get; set; }

        /// <summary>
        /// El tipo del grupo elegido: ingresos o gastos. Sin un grupo no se usa: se ven los dos.
        /// </summary>
        public bool IsIncome { get; set; }
    }
}
