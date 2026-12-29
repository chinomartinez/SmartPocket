namespace SmartPocket.Features.Reports.Shared
{
    /// <summary>
    /// Qué es un período en Reportes: un mes o un año.
    /// </summary>
    public enum ReportGrouping
    {
        Month = 0,
        Year = 1
    }

    /// <summary>
    /// Un período se identifica por su primer día.
    /// </summary>
    public static class ReportGroupingExtensions
    {
        /// <summary>
        /// El primer día del período al que pertenece la fecha.
        /// </summary>
        public static DateOnly PeriodStartOf(this ReportGrouping grouping, DateOnly date)
        {
            return new DateOnly(date.Year, grouping == ReportGrouping.Year ? 1 : date.Month, 1);
        }

        /// <summary>
        /// El primer día del período que sigue al que empieza en <paramref name="periodStart"/>.
        /// </summary>
        public static DateOnly NextPeriodStart(this ReportGrouping grouping, DateOnly periodStart)
        {
            return grouping == ReportGrouping.Year ? periodStart.AddYears(1) : periodStart.AddMonths(1);
        }
    }
}
