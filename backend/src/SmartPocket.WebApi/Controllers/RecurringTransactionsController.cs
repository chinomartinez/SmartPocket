using Microsoft.AspNetCore.Mvc;
using SmartPocket.Features.RecurringTransactions.Create;
using SmartPocket.Features.RecurringTransactions.Get;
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

        [HttpPost]
        public async Task<ActionResult<RecurringTransactionCreateResponse>> Create(
            [FromServices] RecurringTransactionCreateCommandHandler handler,
            [FromBody] RecurringTransactionCreateCommand command,
            CancellationToken cancellation)
        {
            var result = await handler.Create(command, cancellation);

            return result.ToActionResult();
        }
    }
}
