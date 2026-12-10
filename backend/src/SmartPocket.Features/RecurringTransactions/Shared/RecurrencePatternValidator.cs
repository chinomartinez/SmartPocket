using FluentValidation;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Shared.Validators;

namespace SmartPocket.Features.RecurringTransactions.Shared
{
    /// <summary>
    /// Reglas del patrón de recurrencia (ADR-0003). Se incluye en los validators
    /// de creación y de preview.
    /// </summary>
    public class RecurrencePatternValidator<T> : AbstractValidator<T>
        where T : IRecurrencePatternFields
    {
        public const int MaxInterval = 99;
        public const int MaxOccurrenceCount = 1000;

        public RecurrencePatternValidator()
        {
            RuleFor(x => x.Frequency)
                .IsInEnum()
                .WithMessage("La frecuencia no es válida.");

            RuleFor(x => x.Interval)
                .InclusiveBetween(1, MaxInterval)
                .WithMessage($"El intervalo debe estar entre 1 y {MaxInterval}.")
                .When(x => x.Frequency != RecurrenceFrequency.Once);

            RuleFor(x => x.DaysOfWeek)
                .CascadeStop()
                .NotEmpty()
                .WithMessage("Elegí al menos un día de la semana.")
                .Must(days => days.All(Enum.IsDefined))
                .WithMessage("Los días de la semana no son válidos.")
                .When(x => x.Frequency == RecurrenceFrequency.Weekly);

            RuleFor(x => x.DaysOfWeek)
                .Empty()
                .WithMessage("Los días de la semana solo aplican a la frecuencia semanal.")
                .When(x => x.Frequency != RecurrenceFrequency.Weekly);

            RuleFor(x => x.DaysOfMonth)
                .CascadeStop()
                .NotEmpty()
                .WithMessage("Elegí al menos un día del mes.")
                .Must(days => days.All(day => day is >= 1 and <= 31))
                .WithMessage("Los días del mes deben estar entre 1 y 31.")
                .When(x => x.Frequency == RecurrenceFrequency.Monthly);

            RuleFor(x => x.DaysOfMonth)
                .Empty()
                .WithMessage("Los días del mes solo aplican a la frecuencia mensual.")
                .When(x => x.Frequency != RecurrenceFrequency.Monthly);

            RuleFor(x => x.FirstDueDate)
                .CascadeStop()
                .Must(date => date != default)
                .WithMessage("El primer vencimiento debe ser una fecha válida.")
                .Must((x, _) => !HasValidDays(x) || RecurrenceCalendar.IncludesFirstDueDate(x.ToPattern()))
                .WithMessage("El primer vencimiento debe caer en uno de los días elegidos.");

            When(x => x.Frequency == RecurrenceFrequency.Once, () =>
            {
                RuleFor(x => x.EndDate)
                    .Null()
                    .WithMessage("El fin no aplica a la frecuencia única.");

                RuleFor(x => x.OccurrenceCount)
                    .Null()
                    .WithMessage("El fin no aplica a la frecuencia única.");
            }).Otherwise(() =>
            {
                RuleFor(x => x.EndDate)
                    .CascadeStop()
                    .Null()
                    .WithMessage("El fin es por fecha o por cantidad, no ambos.")
                    .When(x => x.OccurrenceCount is not null);

                RuleFor(x => x.EndDate)
                    .Must((x, endDate) => endDate >= x.FirstDueDate)
                    .WithMessage("El fin no puede ser anterior al primer vencimiento.")
                    .When(x => x.EndDate is not null && x.OccurrenceCount is null);

                RuleFor(x => x.OccurrenceCount)
                    .InclusiveBetween(1, MaxOccurrenceCount)
                    .WithMessage($"La cantidad de ocurrencias debe estar entre 1 y {MaxOccurrenceCount}.")
                    .When(x => x.OccurrenceCount is not null);
            });
        }

        /// <summary>
        /// La pertenencia del primer vencimiento al patrón solo se evalúa en frecuencias con días
        /// elegidos y cuando esos días son válidos; si no, el error ya se informa en los días.
        /// </summary>
        private static bool HasValidDays(T fields)
        {
            return fields.Frequency switch
            {
                RecurrenceFrequency.Weekly =>
                    fields.DaysOfWeek is { Count: > 0 } days && days.All(Enum.IsDefined),
                RecurrenceFrequency.Monthly =>
                    fields.DaysOfMonth is { Count: > 0 } days && days.All(day => day is >= 1 and <= 31),
                _ => false,
            };
        }
    }
}
