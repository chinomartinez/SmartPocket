using FluentValidation;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;

namespace SmartPocket.Features.RecurringTransactions.Cancel
{
    public class RecurringTransactionCancelCommandValidator : AbstractValidator<RecurringTransactionCancelCommand>
    {
        public RecurringTransactionCancelCommandValidator(ISmartPocketContext context)
        {
            RuleFor(x => x.RecurringTransactionId)
                .ExistById(context.Query<RecurringTransaction>())
                .WithMessage("La regla no existe.");
        }
    }
}
