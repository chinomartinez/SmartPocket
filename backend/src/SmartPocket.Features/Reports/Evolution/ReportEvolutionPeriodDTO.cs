namespace SmartPocket.Features.Reports.Evolution
{
    /// <summary>
    /// Ingresos y gastos de un período, en la moneda de las cuentas elegidas.
    /// </summary>
    public class ReportEvolutionPeriodDTO
    {
        /// <summary>
        /// El primer día del mes o del año: identifica al período.
        /// </summary>
        public DateOnly PeriodStart { get; set; }

        public decimal Income { get; set; }

        public decimal Expense { get; set; }
    }
}
