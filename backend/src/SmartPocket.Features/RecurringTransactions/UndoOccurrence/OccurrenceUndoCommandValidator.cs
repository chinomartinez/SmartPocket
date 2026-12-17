using FluentValidation;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;

namespace SmartPocket.Features.RecurringTransactions.UndoOccurrence
{
    /// <summary>
    /// Valida que la regla exista. Lo que depende del estado de la ocurrencia lo revisa el handler.
    /// </summary>
    public class OccurrenceUndoCommandValidator : AbstractValidator<OccurrenceUndoCommand>
    {
        public OccurrenceUndoCommandValidator(ISmartPocketContext context)
        {
            RuleFor(x => x.RecurringTransactionId)
                .ExistById(context.Query<RecurringTransaction>())
                .WithMessage("La regla no existe.");
        }
    }
}
