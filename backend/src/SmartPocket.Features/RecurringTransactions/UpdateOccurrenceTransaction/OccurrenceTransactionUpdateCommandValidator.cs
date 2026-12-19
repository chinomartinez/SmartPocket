using FluentValidation;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Persistence;

namespace SmartPocket.Features.RecurringTransactions.UpdateOccurrenceTransaction
{
    /// <summary>
    /// Valida los datos del pago, igual que al confirmar. Lo que depende del estado de la
    /// ocurrencia (que esté Confirmada y que la categoría sea del tipo de la copia) lo revisa el handler.
    /// </summary>
    public class OccurrenceTransactionUpdateCommandValidator : AbstractValidator<OccurrenceTransactionUpdateCommand>
    {
        public OccurrenceTransactionUpdateCommandValidator(
            ISmartPocketContext context,
            UserClock userClock)
        {
            Include(new OccurrencePaymentValidator<OccurrenceTransactionUpdateCommand>(context, userClock));
        }
    }
}
