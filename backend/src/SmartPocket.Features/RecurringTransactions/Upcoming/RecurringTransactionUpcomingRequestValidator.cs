using FluentValidation;
using SmartPocket.Features.Shared.Clock;

namespace SmartPocket.Features.RecurringTransactions.Upcoming
{
    public class RecurringTransactionUpcomingRequestValidator : AbstractValidator<RecurringTransactionUpcomingRequest>
    {
        public RecurringTransactionUpcomingRequestValidator(UserClock userClock)
        {
            var today = userClock.Today();

            RuleFor(x => x.To)
                .Must(date => date >= today)
                .WithMessage("La fecha \"hasta\" no puede ser anterior a hoy.");
        }
    }
}
