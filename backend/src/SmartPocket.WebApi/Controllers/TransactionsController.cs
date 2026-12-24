using Microsoft.AspNetCore.Mvc;
using SmartPocket.Features.Transactions.Create;
using SmartPocket.Features.Transactions.Delete;
using SmartPocket.Features.Transactions.GetById;
using SmartPocket.Features.Transactions.List;
using SmartPocket.Features.Transactions.Shared;
using SmartPocket.Features.Transactions.Update;
using SmartPocket.WebApi.Extensions;

namespace SmartPocket.WebApi.Controllers
{
    [Route("[controller]")]
    [ApiController]
    public class TransactionsController : ControllerBase
    {
        public record ManualTransactionCreateResponse(int Id);

        [HttpPost]
        public async Task<ActionResult<ManualTransactionCreateResponse>> Create(
            [FromServices] ManualTransactionCreateCommandHandler handler,
            [FromBody] ManualTransactionCreateCommand command,
            CancellationToken cancellation)
        {
            var result = await handler.Create(command, cancellation);
            return result.ToActionResult((v) => new ManualTransactionCreateResponse(v));
        }

        [HttpPut("{id}")]
        public async Task<ActionResult> Update(
            [FromServices] ManualTransactionUpdateCommandHandler handler,
            [FromBody] ManualTransactionCreateCommand command,
            [FromRoute] int id,
            CancellationToken cancellation)
        {
            var updateCommand = new ManualTransactionUpdateCommand
            {
                Id = id,
                AccountId = command.AccountId,
                CategoryId = command.CategoryId,
                Amount = command.Amount,
                EffectiveDate = command.EffectiveDate,
                Description = command.Description,
                IsIncome = command.IsIncome
            };

            var result = await handler.Update(updateCommand, cancellation);

            return result.ToActionResult();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ManualTransactionGetByIdDTO>> Get(
            [FromServices] ManualTransactionGetByIdQueryHandler handler,
            [FromRoute] int id,
            CancellationToken cancellation)
        {
            var result = await handler.GetById(id, cancellation);

            return result is null
                ? NotFound($"Transacción con ID {id} no encontrada.")
                : Ok(result);
        }

        [HttpGet("list")]
        public async Task<ActionResult<List<TransactionRowDTO>>> GetList(
            [FromServices] TransactionListQueryHandler handler,
            [FromQuery] TransactionListRequest request,
            CancellationToken cancellation)
        {
            var result = await handler.Get(request, cancellation);
            return Ok(result);
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult> Delete(
            [FromServices] ManualTransactionDeleteCommandHandler handler,
            [FromRoute] int id,
            CancellationToken cancellation)
        {
            var result = await handler.Delete(id, cancellation);
            return result.ToActionResult();
        }
    }
}
