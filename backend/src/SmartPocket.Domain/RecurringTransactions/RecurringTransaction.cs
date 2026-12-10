using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.Transactions;
using SmartPocket.SharedKernel.Entities;
using SmartPocket.SharedKernel.Guards;

namespace SmartPocket.Domain.RecurringTransactions
{
    /// <summary>
    /// Regla de una transacción recurrente: plantilla del movimiento y patrón de recurrencia.
    /// </summary>
    public class RecurringTransaction : BaseAuditEntity<int>
    {
        public Account Account { get; private set; } = default!;
        public int AccountId { get; private set; }

        public Category Category { get; private set; } = default!;
        public int CategoryId { get; private set; }

        /// <summary>
        /// true = ingreso, false = gasto.
        /// </summary>
        public bool IsIncome { get; private set; }

        public string Description { get; private set; } = default!;

        /// <summary>
        /// Monto previsto de la ocurrencia. No es un hecho hasta que se confirma.
        /// </summary>
        public decimal PlannedAmount { get; private set; }

        public RecurrenceFrequency Frequency { get; private set; }

        /// <summary>
        /// Cada cuántos períodos se repite. Siempre 1 en la frecuencia única.
        /// </summary>
        public int Interval { get; private set; }

        /// <summary>
        /// Días de la semana elegidos. Solo para la frecuencia semanal.
        /// </summary>
        public List<DayOfWeek> DaysOfWeek { get; private set; } = [];

        /// <summary>
        /// Días del mes elegidos (1 a 31). Solo para la frecuencia mensual.
        /// Si un día no existe en un mes, se ajusta al último día.
        /// </summary>
        public List<int> DaysOfMonth { get; private set; } = [];

        public DateOnly FirstDueDate { get; private set; }

        /// <summary>
        /// Fin por fecha. Excluyente con <see cref="OccurrenceCount"/>.
        /// </summary>
        public DateOnly? EndDate { get; private set; }

        /// <summary>
        /// Fin por cantidad de ocurrencias desde el primer vencimiento. Excluyente con <see cref="EndDate"/>.
        /// </summary>
        public int? OccurrenceCount { get; private set; }

        private RecurringTransaction()
        {
            // PARA EF Core
        }

        public RecurringTransaction(
            int accountId,
            int categoryId,
            bool isIncome,
            string description,
            decimal plannedAmount,
            RecurrencePattern pattern)
        {
            accountId.ThrowIsNegativeOrZero(nameof(accountId));
            categoryId.ThrowIsNegativeOrZero(nameof(categoryId));
            plannedAmount.ThrowIsNegativeOrZero(nameof(plannedAmount));

            AccountId = accountId;
            CategoryId = categoryId;
            IsIncome = isIncome;
            Description = description.GetIfNotNullOrWhiteSpace(nameof(description));
            PlannedAmount = plannedAmount;

            SetPattern(pattern);
        }

        /// <summary>
        /// Devuelve el patrón de recurrencia de la regla.
        /// </summary>
        public RecurrencePattern GetPattern()
        {
            return new RecurrencePattern(
                Frequency,
                FirstDueDate,
                Interval,
                DaysOfWeek,
                DaysOfMonth,
                EndDate,
                OccurrenceCount);
        }

        /// <summary>
        /// Calcula el próximo vencimiento de la regla; null si ya no tiene ocurrencias.
        /// </summary>
        public DateOnly? GetNextDueDate(DateOnly today)
        {
            return RecurrenceCalendar.NextDueDate(GetPattern(), today);
        }

        private void SetPattern(RecurrencePattern pattern)
        {
            ArgumentNullException.ThrowIfNull(pattern);

            if (!Enum.IsDefined(pattern.Frequency))
                throw new ArgumentOutOfRangeException(nameof(pattern), "Frecuencia no soportada.");

            if (pattern.FirstDueDate == default)
                throw new ArgumentException("El primer vencimiento debe ser una fecha válida.", nameof(pattern));

            var isOnce = pattern.Frequency == RecurrenceFrequency.Once;

            if (!isOnce && pattern.Interval < 1)
                throw new ArgumentOutOfRangeException(nameof(pattern), "El intervalo debe ser mayor o igual a 1.");

            if (pattern.EndDate is not null && pattern.OccurrenceCount is not null)
                throw new ArgumentException("El fin es por fecha o por cantidad, no ambos.", nameof(pattern));

            if (pattern.EndDate is { } endDate && endDate < pattern.FirstDueDate)
                throw new ArgumentException("El fin no puede ser anterior al primer vencimiento.", nameof(pattern));

            if (pattern.OccurrenceCount is < 1)
                throw new ArgumentOutOfRangeException(nameof(pattern), "La cantidad de ocurrencias debe ser mayor o igual a 1.");

            var daysOfWeek = pattern.Frequency == RecurrenceFrequency.Weekly
                ? (pattern.DaysOfWeek ?? []).Distinct().Order().ToList()
                : [];

            var daysOfMonth = pattern.Frequency == RecurrenceFrequency.Monthly
                ? (pattern.DaysOfMonth ?? []).Distinct().Order().ToList()
                : [];

            if (pattern.Frequency == RecurrenceFrequency.Weekly && daysOfWeek.Count == 0)
                throw new ArgumentException("La frecuencia semanal requiere al menos un día.", nameof(pattern));

            if (pattern.Frequency == RecurrenceFrequency.Monthly && daysOfMonth.Count == 0)
                throw new ArgumentException("La frecuencia mensual requiere al menos un día.", nameof(pattern));

            if (daysOfMonth.Any(day => day is < 1 or > 31))
                throw new ArgumentOutOfRangeException(nameof(pattern), "Los días del mes deben estar entre 1 y 31.");

            Frequency = pattern.Frequency;
            FirstDueDate = pattern.FirstDueDate;
            Interval = isOnce ? 1 : pattern.Interval;
            DaysOfWeek = daysOfWeek;
            DaysOfMonth = daysOfMonth;
            EndDate = isOnce ? null : pattern.EndDate;
            OccurrenceCount = isOnce ? null : pattern.OccurrenceCount;

            if (!RecurrenceCalendar.IncludesFirstDueDate(GetPattern()))
                throw new ArgumentException("El primer vencimiento debe caer en uno de los días elegidos.", nameof(pattern));
        }
    }
}
