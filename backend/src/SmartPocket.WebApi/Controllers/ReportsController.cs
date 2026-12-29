using Microsoft.AspNetCore.Mvc;
using SmartPocket.Features.Reports.Breakdown;
using SmartPocket.Features.Reports.Evolution;
using SmartPocket.Features.Reports.GroupTransactions;
using SmartPocket.Features.Transactions.Shared;
using SmartPocket.WebApi.Extensions;

namespace SmartPocket.WebApi.Controllers
{
    [Route("[controller]")]
    [ApiController]
    public class ReportsController : ControllerBase
    {
        /// <summary>
        /// Ingresos y gastos de las cuentas elegidas por mes o por año, desde la primera transacción
        /// hasta el período actual. Las cuentas van repetidas: accountIds=1&amp;accountIds=2. Con un grupo
        /// (group.kind y, si es una categoría, group.categoryId) suma solo el suyo, sin cambiar los períodos.
        /// </summary>
        [HttpGet("evolution")]
        public async Task<ActionResult<List<ReportEvolutionPeriodDTO>>> GetEvolution(
            [FromServices] ReportEvolutionQueryHandler handler,
            [FromQuery] ReportEvolutionRequest request,
            CancellationToken cancellation)
        {
            var result = await handler.Get(request, cancellation);
            return result.ToActionResult();
        }

        /// <summary>
        /// Los gastos o los ingresos de un mes o de un año repartidos por categoría, de mayor a menor. Las
        /// transferencias y los pagos de resumen, que no tienen categoría, van cada uno en su grupo.
        /// </summary>
        [HttpGet("breakdown")]
        public async Task<ActionResult<List<ReportBreakdownGroupDTO>>> GetBreakdown(
            [FromServices] ReportBreakdownQueryHandler handler,
            [FromQuery] ReportBreakdownRequest request,
            CancellationToken cancellation)
        {
            var result = await handler.Get(request, cancellation);
            return result.ToActionResult();
        }

        /// <summary>
        /// Las transacciones de un grupo del desglose en un mes o en un año, de la más nueva a la más
        /// vieja. El grupo va en group.kind y, si es una categoría, group.categoryId.
        /// </summary>
        [HttpGet("transactions")]
        public async Task<ActionResult<List<TransactionRowDTO>>> GetGroupTransactions(
            [FromServices] ReportGroupTransactionsQueryHandler handler,
            [FromQuery] ReportGroupTransactionsRequest request,
            CancellationToken cancellation)
        {
            var result = await handler.Get(request, cancellation);
            return result.ToActionResult();
        }
    }
}
