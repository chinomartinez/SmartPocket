using Microsoft.AspNetCore.Mvc;
using SmartPocket.Features.RecurringTransactions.Create;
using SmartPocket.Features.RecurringTransactions.Get;
using SmartPocket.Features.RecurringTransactions.Preview;
using SmartPocket.Features.RecurringTransactions.Upcoming;
using SmartPocket.WebApi.Extensions;

namespace SmartPocket.WebApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class RecurringTransactionsController : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<List<RecurringTransactionGetDTO>>> Get(
            [FromServices] RecurringTransactionGetQueryHandler handler,
            CancellationToken cancellation)
        {
            var result = await handler.GetAll(cancellation);

            return Ok(result);
        }

        /// <summary>
        /// Próximos: las ocurrencias de todas las reglas desde hoy hasta la fecha "hasta".
        /// </summary>
        [HttpGet("upcoming")]
        public async Task<ActionResult<List<RecurringTransactionUpcomingItemDTO>>> GetUpcoming(
            [FromServices] RecurringTransactionUpcomingQueryHandler handler,
            [FromQuery] RecurringTransactionUpcomingRequest request,
            CancellationToken cancellation)
        {
            var result = await handler.GetUpcoming(request, cancellation);

            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult<RecurringTransactionCreateResponse>> Create(
            [FromServices] RecurringTransactionCreateCommandHandler handler,
            [FromBody] RecurringTransactionCreateCommand command,
            CancellationToken cancellation)
        {
            var result = await handler.Create(command, cancellation);

            return result.ToActionResult();
        }

        /// <summary>
        /// Devuelve las próximas ocurrencias de un patrón sin persistir.
        /// </summary>
        [HttpPost("preview")]
        public async Task<ActionResult<RecurringTransactionPreviewResponse>> Preview(
            [FromServices] RecurringTransactionPreviewQueryHandler handler,
            [FromBody] RecurringTransactionPreviewRequest request,
            CancellationToken cancellation)
        {
            var result = await handler.Preview(request, cancellation);

            return result.ToActionResult();
        }
    }
}
