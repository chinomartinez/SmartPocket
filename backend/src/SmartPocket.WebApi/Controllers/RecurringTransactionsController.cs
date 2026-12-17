using Microsoft.AspNetCore.Mvc;
using SmartPocket.Features.RecurringTransactions.ConfirmOccurrence;
using SmartPocket.Features.RecurringTransactions.Create;
using SmartPocket.Features.RecurringTransactions.Get;
using SmartPocket.Features.RecurringTransactions.Preview;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.RecurringTransactions.SkipOccurrence;
using SmartPocket.Features.RecurringTransactions.UndoOccurrence;
using SmartPocket.Features.RecurringTransactions.UpdateOccurrenceTransaction;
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
        /// Confirma una ocurrencia, identificada por regla + vencimiento (yyyy-MM-dd), con los
        /// datos del pago real. Sirve también para una Programada (por adelantado).
        /// </summary>
        [HttpPost("{id}/occurrences/{dueDate}/confirm")]
        public async Task<ActionResult> ConfirmOccurrence(
            [FromServices] OccurrenceConfirmCommandHandler handler,
            [FromRoute] int id,
            [FromRoute] DateOnly dueDate,
            [FromBody] OccurrencePaymentRequest request,
            CancellationToken cancellation)
        {
            var command = new OccurrenceConfirmCommand
            {
                RecurringTransactionId = id,
                DueDate = dueDate,
                Amount = request.Amount,
                PaymentDate = request.PaymentDate,
                AccountId = request.AccountId,
                CategoryId = request.CategoryId,
                Description = request.Description,
            };

            var result = await handler.Confirm(command, cancellation);

            return result.ToActionResult();
        }

        /// <summary>
        /// Edita la transacción de una ocurrencia Confirmada, identificada por regla + vencimiento
        /// (yyyy-MM-dd), con los datos corregidos del pago. La copia de la plantilla no cambia.
        /// </summary>
        [HttpPut("{id}/occurrences/{dueDate}/transaction")]
        public async Task<ActionResult> UpdateOccurrenceTransaction(
            [FromServices] OccurrenceTransactionUpdateCommandHandler handler,
            [FromRoute] int id,
            [FromRoute] DateOnly dueDate,
            [FromBody] OccurrencePaymentRequest request,
            CancellationToken cancellation)
        {
            var command = new OccurrenceTransactionUpdateCommand
            {
                RecurringTransactionId = id,
                DueDate = dueDate,
                Amount = request.Amount,
                PaymentDate = request.PaymentDate,
                AccountId = request.AccountId,
                CategoryId = request.CategoryId,
                Description = request.Description,
            };

            var result = await handler.Update(command, cancellation);

            return result.ToActionResult();
        }

        /// <summary>
        /// Omite una ocurrencia, identificada por regla + vencimiento (yyyy-MM-dd): Programada (por
        /// adelantado), Pendiente o Confirmada (borra su transacción).
        /// </summary>
        [HttpPost("{id}/occurrences/{dueDate}/skip")]
        public async Task<ActionResult> SkipOccurrence(
            [FromServices] OccurrenceSkipCommandHandler handler,
            [FromRoute] int id,
            [FromRoute] DateOnly dueDate,
            CancellationToken cancellation)
        {
            var command = new OccurrenceSkipCommand
            {
                RecurringTransactionId = id,
                DueDate = dueDate,
            };

            var result = await handler.Skip(command, cancellation);

            return result.ToActionResult();
        }

        /// <summary>
        /// Deshace una Confirmada (borra su transacción) u Omitida, identificada por regla +
        /// vencimiento (yyyy-MM-dd). Si el vencimiento ya llegó, vuelve a Pendiente; si no, vuelve a
        /// Programada o desaparece si la regla ya no genera esa fecha.
        /// </summary>
        [HttpPost("{id}/occurrences/{dueDate}/undo")]
        public async Task<ActionResult> UndoOccurrence(
            [FromServices] OccurrenceUndoCommandHandler handler,
            [FromRoute] int id,
            [FromRoute] DateOnly dueDate,
            CancellationToken cancellation)
        {
            var command = new OccurrenceUndoCommand
            {
                RecurringTransactionId = id,
                DueDate = dueDate,
            };

            var result = await handler.Undo(command, cancellation);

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
