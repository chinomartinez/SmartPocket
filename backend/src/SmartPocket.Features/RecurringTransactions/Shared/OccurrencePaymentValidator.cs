using FluentValidation;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;

namespace SmartPocket.Features.RecurringTransactions.Shared
{
    /// <summary>
    /// Valida los datos del pago de una ocurrencia. Se incluye en los validators de confirmar y de
    /// editar la transacción. Lo que depende del estado de la ocurrencia (que se pueda confirmar o
    /// editar, y que la categoría sea del tipo de la copia) lo revisa el handler.
    /// </summary>
    public class OccurrencePaymentValidator<T> : AbstractValidator<T>
        where T : class, IOccurrencePaymentFields
    {
        public OccurrencePaymentValidator(
            ISmartPocketContext context,
            UserClock userClock)
        {
            var today = userClock.Today();

            RuleFor(x => x.RecurringTransactionId)
                .ExistById(context.Query<RecurringTransaction>())
                .WithMessage("La regla no existe.");

            RuleFor(x => x.Amount)
                .GreaterThan(0)
                .WithMessage("El monto debe ser mayor a cero.");

            RuleFor(x => x.PaymentDate)
                .NotEmpty()
                .WithMessage("La fecha de pago es obligatoria.")
                .LessThanOrEqualTo(today)
                .WithMessage("La fecha de pago no puede ser posterior a hoy.");

            RuleFor(x => x.AccountId)
                .ExistById(context.Query<Account>())
                .WithMessage("La cuenta no existe.");

            RuleFor(x => x.CategoryId)
                .ExistById(context.Query<Category>())
                .WithMessage("La categoría no existe.");

            RuleFor(x => x.Description)
                .Must(description => !string.IsNullOrWhiteSpace(description))
                .WithMessage("La descripción es obligatoria.")
                .MaximumLength(300)
                .WithMessage("La descripción no puede superar los 300 caracteres.");
        }
    }
}
