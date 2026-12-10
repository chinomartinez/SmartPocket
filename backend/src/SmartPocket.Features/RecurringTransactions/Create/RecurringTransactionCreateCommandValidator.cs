using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;

namespace SmartPocket.Features.RecurringTransactions.Create
{
    public class RecurringTransactionCreateCommandValidator : AbstractValidator<RecurringTransactionCreateCommand>
    {
        public RecurringTransactionCreateCommandValidator(
            ISmartPocketContext context,
            UserClock userClock)
        {
            var today = userClock.Today();
            var earliestAllowedDate = today.AddMonths(-12);

            RuleFor(x => x.AccountId)
                .ExistById(context.Query<Account>());

            RuleFor(x => x.CategoryId)
                .ExistById(context.Query<Category>());

            RuleFor(x => x.Description)
                .CascadeStop()
                .NotEmpty()
                .MaximumLength(300);

            RuleFor(x => x.PlannedAmount)
                .GreaterThan(0);

            RuleFor(x => x.FirstDueDate)
                .Must(date => date >= earliestAllowedDate)
                .WithMessage("El primer vencimiento no puede ser anterior a 12 meses.")
                .When(x => x.FirstDueDate != default);

            Include(new RecurrencePatternValidator<RecurringTransactionCreateCommand>());
        }
    }
}
