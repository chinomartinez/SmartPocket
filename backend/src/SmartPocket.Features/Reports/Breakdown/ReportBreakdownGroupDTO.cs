using System.Text.Json.Serialization;
using SmartPocket.Features.Reports.Shared;
using SmartPocket.Features.Shared.Icons;

namespace SmartPocket.Features.Reports.Breakdown
{
    /// <summary>
    /// Un grupo del desglose con su monto, en la moneda de las cuentas elegidas.
    /// </summary>
    public class ReportBreakdownGroupDTO
    {
        [JsonConverter(typeof(JsonStringEnumConverter<ReportGroupKind>))]
        public ReportGroupKind Kind { get; set; }

        /// <summary>
        /// Solo la tienen los grupos de esa clase.
        /// </summary>
        public ReportBreakdownCategoryDTO? Category { get; set; }

        public decimal Amount { get; set; }
    }

    public class ReportBreakdownCategoryDTO
    {
        public int Id { get; set; }
        public string Name { get; set; } = default!;
        public IconDTO Icon { get; set; } = default!;
    }
}
