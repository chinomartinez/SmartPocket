using FluentValidation;
using SmartPocket.Features.RecurringTransactions.Shared;

namespace SmartPocket.Features.RecurringTransactions.Preview
{
    public class RecurringTransactionPreviewRequestValidator : AbstractValidator<RecurringTransactionPreviewRequest>
    {
        public RecurringTransactionPreviewRequestValidator()
        {
            Include(new RecurrencePatternValidator<RecurringTransactionPreviewRequest>());
        }
    }
}
