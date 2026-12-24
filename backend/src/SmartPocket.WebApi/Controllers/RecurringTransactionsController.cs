using Microsoft.AspNetCore.Mvc;
using SmartPocket.Features.RecurringTransactions.Cancel;
using SmartPocket.Features.RecurringTransactions.ConfirmOccurrence;
using SmartPocket.Features.RecurringTransactions.Create;
using SmartPocket.Features.RecurringTransactions.Delete;
using SmartPocket.Features.RecurringTransactions.Detail;
using SmartPocket.Features.RecurringTransactions.Get;
using SmartPocket.Features.RecurringTransactions.GetOccurrence;
using SmartPocket.Features.RecurringTransactions.History;
using SmartPocket.Features.RecurringTransactions.Preview;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.RecurringTransactions.SkipOccurrence;
using SmartPocket.Features.RecurringTransactions.SkipOverdue;
using SmartPocket.Features.RecurringTransactions.UndoOccurrence;
using SmartPocket.Features.RecurringTransactions.Update;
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
        public async Task<ActionResult<List<OccurrenceItemDTO>>> GetUpcoming(
            [FromServices] RecurringTransactionUpcomingQueryHandler handler,
            [FromQuery] RecurringTransactionUpcomingRequest request,
            CancellationToken cancellation)
        {
            var result = await handler.GetUpcoming(request, cancellation);

            return result.ToActionResult();
        }

        /// <summary>
        /// Detalle de una regla: sus datos, sus Vencidas, sus próximas fechas y la cantidad de pagos
        /// registrados.
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<RecurringTransactionDetailDTO>> GetDetail(
            [FromServices] RecurringTransactionDetailQueryHandler handler,
            [FromRoute] int id,
            CancellationToken cancellation)
        {
            var result = await handler.TryGet(id, cancellation);

            return result is null ? NotFound($"Regla con ID {id} no encontrada.") : Ok(result);
        }

        /// <summary>
        /// Historial de una regla: lo resuelto con fecha anterior a hoy, dentro del período (desde y
        /// hasta incluidos), del más nuevo al más viejo.
        /// </summary>
        [HttpGet("{id}/history")]
        public async Task<ActionResult<List<OccurrenceItemDTO>>> GetHistory(
            [FromServices] RecurringTransactionHistoryQueryHandler handler,
            [FromRoute] int id,
            [FromQuery] RecurringTransactionHistoryRequest request,
            CancellationToken cancellation)
        {
            var query = new RecurringTransactionHistoryQuery
            {
                RecurringTransactionId = id,
                From = request.From,
                To = request.To,
            };

            var result = await handler.GetHistory(query, cancellation);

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
        /// Edita la regla. Lo ya guardado no cambia: solo afecta a las Programadas.
        /// </summary>
        [HttpPut("{id}")]
        public async Task<ActionResult> Update(
            [FromServices] RecurringTransactionUpdateCommandHandler handler,
            [FromRoute] int id,
            [FromBody] RecurringTransactionUpdateCommand command,
            CancellationToken cancellation)
        {
            command.Id = id;

            var result = await handler.Update(command, cancellation);

            return result.ToActionResult();
        }

        /// <summary>
        /// Cancela la regla: deja de generar fechas posteriores a hoy. Lo guardado se conserva y las
        /// Vencidas se pueden seguir resolviendo. Para volver a activarla, se edita.
        /// </summary>
        [HttpPost("{id}/cancel")]
        public async Task<ActionResult> Cancel(
            [FromServices] RecurringTransactionCancelCommandHandler handler,
            [FromRoute] int id,
            CancellationToken cancellation)
        {
            var command = new RecurringTransactionCancelCommand { RecurringTransactionId = id };

            var result = await handler.Cancel(command, cancellation);

            return result.ToActionResult();
        }

        /// <summary>
        /// Elimina la regla y oculta sus ocurrencias. Sus pagos se conservan como transacciones
        /// manuales o, con deleteTransactions=true, se eliminan también.
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<ActionResult> Delete(
            [FromServices] RecurringTransactionDeleteCommandHandler handler,
            [FromRoute] int id,
            [FromQuery] bool deleteTransactions,
            CancellationToken cancellation)
        {
            var command = new RecurringTransactionDeleteCommand
            {
                RecurringTransactionId = id,
                DeleteTransactions = deleteTransactions,
            };

            var result = await handler.Delete(command, cancellation);

            return result.ToActionResult();
        }

        /// <summary>
        /// Una ocurrencia guardada, identificada por regla + vencimiento (yyyy-MM-dd). Una Programada no
        /// se guarda: devuelve 404.
        /// </summary>
        [HttpGet("{id}/occurrences/{dueDate}")]
        public async Task<ActionResult<OccurrenceItemDTO>> GetOccurrence(
            [FromServices] OccurrenceGetQueryHandler handler,
            [FromRoute] int id,
            [FromRoute] DateOnly dueDate,
            CancellationToken cancellation)
        {
            var result = await handler.TryGet(id, dueDate, cancellation);

            return result is null
                ? NotFound($"La regla con ID {id} no tiene una ocurrencia guardada el {dueDate:dd/MM/yyyy}.")
                : Ok(result);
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
        /// Omitir todas las vencidas: pasa a Omitida todas las Pendientes de la regla con fecha
        /// anterior a hoy.
        /// </summary>
        [HttpPost("{id}/occurrences/skip-overdue")]
        public async Task<ActionResult> SkipOverdue(
            [FromServices] RecurringTransactionSkipOverdueCommandHandler handler,
            [FromRoute] int id,
            CancellationToken cancellation)
        {
            var command = new RecurringTransactionSkipOverdueCommand { RecurringTransactionId = id };

            var result = await handler.SkipOverdue(command, cancellation);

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
