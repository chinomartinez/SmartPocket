using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;

namespace SmartPocket.Features.RecurringTransactions.Create
{
    public class RecurringTransactionCreateCommandValidator : AbstractValidator<RecurringTransactionCreateCommand>
    {
        public RecurringTransactionCreateCommandValidator(
            ISmartPocketContext context,
            TimeProvider timeProvider)
        {
            var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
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
                .CascadeStop()
                .Must(date => date != default)
                .WithMessage("El primer vencimiento debe ser una fecha válida.")
                .Must(date => date >= earliestAllowedDate)
                .WithMessage("El primer vencimiento no puede ser anterior a 12 meses.");
        }
    }
}
