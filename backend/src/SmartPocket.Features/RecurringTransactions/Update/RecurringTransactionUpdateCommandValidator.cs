using FluentValidation;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;

namespace SmartPocket.Features.RecurringTransactions.Update
{
    /// <summary>
    /// Valida igual que crear, salvo "Comienza el", que puede quedar como estaba aunque sea pasada (lo
    /// revisa el handler, porque depende de la regla guardada), y "Termina el", que no puede ser
    /// anterior a hoy (C8). Un fin que deja todo en el pasado no es un error: la regla queda
    /// Finalizada (H28).
    /// </summary>
    public class RecurringTransactionUpdateCommandValidator : AbstractValidator<RecurringTransactionUpdateCommand>
    {
        public RecurringTransactionUpdateCommandValidator(
            ISmartPocketContext context,
            UserClock userClock)
        {
            var today = userClock.Today();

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

            // El error "anterior a 'Comienza el'" ya lo da el validator del patrón.
            RuleFor(x => x.EndDate)
                .Must(endDate => endDate >= today)
                .WithMessage("\"Termina el\" no puede ser anterior a hoy.")
                .When(x => x.Frequency != RecurrenceFrequency.Once
                    && x.OccurrenceCount is null
                    && x.EndDate >= x.StartDate);

            Include(new RecurrencePatternValidator<RecurringTransactionUpdateCommand>());
        }
    }
}
