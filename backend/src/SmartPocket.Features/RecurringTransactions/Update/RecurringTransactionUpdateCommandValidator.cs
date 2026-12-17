using FluentValidation;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;

namespace SmartPocket.Features.RecurringTransactions.Update
{
    /// <summary>
    /// Valida igual que crear, salvo "Comienza el" y "Termina el", que pueden quedar como estaban
    /// aunque sean pasados: eso lo revisa el handler, porque depende de la regla guardada (C8).
    /// </summary>
    public class RecurringTransactionUpdateCommandValidator : AbstractValidator<RecurringTransactionUpdateCommand>
    {
        public RecurringTransactionUpdateCommandValidator(ISmartPocketContext context)
        {
            RuleFor(x => x.Id)
                .ExistById(context.Query<RecurringTransaction>())
                .WithMessage("La regla no existe.");

            RuleFor(x => x.AccountId)
                .ExistById(context.Query<Account>());

            // Cualquier tipo: el selector Ingreso / Gasto solo filtra (H32).
            RuleFor(x => x.CategoryId)
                .ExistById(context.Query<Category>());

            RuleFor(x => x.Description)
                .CascadeStop()
                .NotEmpty()
                .MaximumLength(300);

            RuleFor(x => x.PlannedAmount)
                .GreaterThan(0);

            Include(new RecurrencePatternValidator<RecurringTransactionUpdateCommand>());
        }
    }
}
