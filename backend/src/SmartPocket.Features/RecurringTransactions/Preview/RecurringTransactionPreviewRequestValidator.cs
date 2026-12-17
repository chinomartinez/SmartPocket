using FluentValidation;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;

namespace SmartPocket.Features.RecurringTransactions.Preview
{
    public class RecurringTransactionPreviewRequestValidator : AbstractValidator<RecurringTransactionPreviewRequest>
    {
        public RecurringTransactionPreviewRequestValidator(ISmartPocketContext context)
        {
            RuleFor(x => x.RecurringTransactionId!.Value)
                .ExistById(context.Query<RecurringTransaction>())
                .WithMessage("La regla no existe.")
                .OverridePropertyName(nameof(RecurringTransactionPreviewRequest.RecurringTransactionId))
                .When(x => x.RecurringTransactionId is not null);

            Include(new RecurrencePatternValidator<RecurringTransactionPreviewRequest>());
        }
    }
}
