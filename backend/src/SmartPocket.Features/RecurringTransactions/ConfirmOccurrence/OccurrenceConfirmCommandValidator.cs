using FluentValidation;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Persistence;

namespace SmartPocket.Features.RecurringTransactions.ConfirmOccurrence
{
    /// <summary>
    /// Valida los datos del pago. Lo que depende del estado de la ocurrencia (que se pueda
    /// confirmar y que la categoría sea del tipo de la copia) lo revisa el handler.
    /// </summary>
    public class OccurrenceConfirmCommandValidator : AbstractValidator<OccurrenceConfirmCommand>
    {
        public OccurrenceConfirmCommandValidator(
            ISmartPocketContext context,
            UserClock userClock)
        {
            Include(new OccurrencePaymentValidator<OccurrenceConfirmCommand>(context, userClock));
        }
    }
}
