using FluentValidation;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;

namespace SmartPocket.Features.RecurringTransactions.History
{
    public class RecurringTransactionHistoryQueryValidator : AbstractValidator<RecurringTransactionHistoryQuery>
    {
        public RecurringTransactionHistoryQueryValidator(ISmartPocketContext context)
        {
            RuleFor(x => x.RecurringTransactionId)
                .ExistById(context.Query<RecurringTransaction>())
                .WithMessage("La regla no existe.");

            RuleFor(x => x.To)
                .GreaterThanOrEqualTo(x => x.From)
                .WithMessage("La fecha \"hasta\" no puede ser anterior a la fecha \"desde\".");
        }
    }
}
