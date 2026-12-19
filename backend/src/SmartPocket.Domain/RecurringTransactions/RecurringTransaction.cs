using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.Transactions;
using SmartPocket.SharedKernel.Entities;
using SmartPocket.SharedKernel.Guards;

namespace SmartPocket.Domain.RecurringTransactions
{
    /// <summary>
    /// Regla de una transacción recurrente: plantilla del movimiento y patrón de recurrencia.
    /// El tipo (ingreso o gasto) sale de la categoría.
    /// </summary>
    public class RecurringTransaction : BaseAuditEntity<int>
    {
        public Account Account { get; private set; } = default!;
        public int AccountId { get; private set; }

        public Category Category { get; private set; } = default!;
        public int CategoryId { get; private set; }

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

        /// <summary>
        /// "Comienza el": fecha desde la que corre la regla (ADR-0006). No es un vencimiento,
        /// salvo en las frecuencias diaria, anual y única.
        /// </summary>
        public DateOnly StartDate { get; private set; }

        /// <summary>
        /// Fin por fecha. Excluyente con <see cref="OccurrenceCount"/>.
        /// </summary>
        public DateOnly? EndDate { get; private set; }

        /// <summary>
        /// Fin por cantidad de vencimientos desde "Comienza el". Excluyente con <see cref="EndDate"/>.
        /// </summary>
        public int? OccurrenceCount { get; private set; }

        /// <summary>
        /// Fecha desde la que la regla genera ocurrencias: hoy, al crearla o editarla. Las fechas del
        /// calendario anteriores nunca se guardan (el hueco, H6), aunque cuenten para el fin.
        /// </summary>
        public DateOnly GeneratesFrom { get; private set; }

        /// <summary>
        /// Confirmación automática: el vencimiento se confirma solo si se procesa ese mismo día
        /// (H19). Si se procesa tarde, queda Pendiente con la marca (H21, ADR-0005).
        /// </summary>
        public bool AutoConfirm { get; private set; }

        /// <summary>
        /// Fecha de cancelación: la regla no genera fechas posteriores. Lo guardado, también lo
        /// resuelto por adelantado, se conserva (H9, C10). Editar la regla la quita (H10).
        /// </summary>
        public DateOnly? CancelledOn { get; private set; }

        public bool IsCancelled => CancelledOn is not null;

        private RecurringTransaction()
        {
            // PARA EF Core
        }

        public RecurringTransaction(
            int accountId,
            int categoryId,
            string description,
            decimal plannedAmount,
            RecurrencePattern pattern,
            DateOnly generatesFrom,
            bool autoConfirm = false)
        {
            Update(accountId, categoryId, description, plannedAmount, pattern, generatesFrom, autoConfirm);
        }

        /// <summary>
        /// Devuelve el patrón de recurrencia de la regla.
        /// </summary>
        public RecurrencePattern GetPattern()
        {
            return new RecurrencePattern(
                Frequency,
                StartDate,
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

        /// <summary>
        /// Crea, con la copia de la plantilla, los vencimientos que ya llegaron y todavía no están
        /// guardados: las fechas del calendario desde <see cref="GeneratesFrom"/> hasta hoy (o hasta la
        /// fecha de cancelación) que no
        /// figuran en <paramref name="storedDueDates"/>. No toca lo guardado (H36).
        /// <paramref name="storedDueDates"/> son todas las fechas guardadas de la regla: con "Después de
        /// N veces" cuentan para el fin.
        /// <para>
        /// Sin confirmación automática quedan Pendientes. Con ella, la de hoy queda Confirmada
        /// (automática) y las anteriores, procesadas tarde, Pendientes con la marca (H19, H21).
        /// </para>
        /// </summary>
        /// <param name="isIncome">El tipo de la categoría de la regla: lo lleva la transacción de la confirmación automática.</param>
        public IReadOnlyList<RecurringTransactionOccurrence> CreateDueOccurrences(
            IReadOnlyCollection<DateOnly> storedDueDates,
            DateOnly today,
            bool isIncome)
        {
            ArgumentNullException.ThrowIfNull(storedDueDates);

            var lastDate = CancelledOn is { } cancelledOn && cancelledOn < today ? cancelledOn : today;

            return RecurrenceTimeline.DueDates(GetPattern(), storedDueDates.ToHashSet(), GeneratesFrom)
                .TakeWhile(date => date <= lastDate)
                .Where(date => date >= GeneratesFrom && !storedDueDates.Contains(date))
                .Select(date => CreateDueOccurrence(date, today, isIncome))
                .ToList();
        }

        private RecurringTransactionOccurrence CreateDueOccurrence(DateOnly dueDate, DateOnly today, bool isIncome)
        {
            if (!AutoConfirm)
                return RecurringTransactionOccurrence.Pending(this, dueDate);

            return dueDate == today
                ? RecurringTransactionOccurrence.ConfirmedAutomatically(this, dueDate, isIncome)
                : RecurringTransactionOccurrence.PendingAutoConfirmFailed(this, dueDate);
        }

        /// <summary>
        /// Indica si la fecha es una Programada de la línea de tiempo de la regla: una fecha del
        /// calendario igual o posterior a hoy sin ocurrencia guardada. <paramref name="stored"/> son
        /// todas las ocurrencias guardadas de la regla: con "Después de N veces" cuentan para el fin,
        /// así no se acepta una fecha que quedó más allá (ticket 11).
        /// </summary>
        public bool IsScheduled(DateOnly dueDate, IEnumerable<TimelineOccurrence> stored, DateOnly today)
        {
            return RecurrenceTimeline.Build(GetPattern(), stored, today, CancelledOn)
                .TakeWhile(occurrence => occurrence.DueDate <= dueDate)
                .Any(occurrence => occurrence.DueDate == dueDate && occurrence.Status == OccurrenceStatus.Scheduled);
        }

        /// <summary>
        /// El estado de la regla: Cancelada, Activa o Finalizada (C7). <paramref name="stored"/> son
        /// todas las ocurrencias guardadas de la regla.
        /// </summary>
        public RecurringTransactionStatus GetStatus(IEnumerable<TimelineOccurrence> stored, DateOnly today)
        {
            return RecurrenceTimeline.Summarize(GetPattern(), stored, today, CancelledOn).Status;
        }

        /// <summary>
        /// Cancela la regla: desde mañana no genera más fechas (H9). Los vencimientos que ya llegaron
        /// tienen que estar procesados antes.
        /// </summary>
        public void Cancel(DateOnly today)
        {
            if (IsCancelled)
                throw new InvalidOperationException("La regla ya está cancelada.");

            CancelledOn = today;
        }

        /// <summary>
        /// Guarda una Programada que el usuario resuelve por adelantado (H20): queda Pendiente,
        /// con la copia de la plantilla de este momento, lista para resolverse.
        /// </summary>
        public RecurringTransactionOccurrence CreateScheduledOccurrence(
            DateOnly dueDate,
            IEnumerable<TimelineOccurrence> stored,
            DateOnly today)
        {
            if (!IsScheduled(dueDate, stored, today))
                throw new InvalidOperationException($"El {dueDate:dd/MM/yyyy} no es una fecha Programada de la regla.");

            return RecurringTransactionOccurrence.Pending(this, dueDate);
        }

        /// <summary>
        /// Edita la plantilla, el patrón y la confirmación automática. Desde hoy genera con los datos
        /// nuevos: las fechas pasadas que no están guardadas nunca se generan (el hueco, H6). Las
        /// ocurrencias guardadas no cambian (P1, H23, H24). Si estaba cancelada, vuelve a estar
        /// activa (H10).
        /// </summary>
        public void Update(
            int accountId,
            int categoryId,
            string description,
            decimal plannedAmount,
            RecurrencePattern pattern,
            DateOnly generatesFrom,
            bool autoConfirm)
        {
            accountId.ThrowIsNegativeOrZero(nameof(accountId));
            categoryId.ThrowIsNegativeOrZero(nameof(categoryId));
            plannedAmount.ThrowIsNegativeOrZero(nameof(plannedAmount));

            AccountId = accountId;
            CategoryId = categoryId;
            Description = description.GetIfNotNullOrWhiteSpace(nameof(description));
            PlannedAmount = plannedAmount;
            GeneratesFrom = generatesFrom;
            AutoConfirm = autoConfirm;
            CancelledOn = null;

            SetPattern(pattern);
        }

        private void SetPattern(RecurrencePattern pattern)
        {
            ArgumentNullException.ThrowIfNull(pattern);

            if (!Enum.IsDefined(pattern.Frequency))
                throw new ArgumentOutOfRangeException(nameof(pattern), "Frecuencia no soportada.");

            if (pattern.StartDate == default)
                throw new ArgumentException("\"Comienza el\" debe ser una fecha válida.", nameof(pattern));

            var isOnce = pattern.Frequency == RecurrenceFrequency.Once;

            if (!isOnce && pattern.Interval < 1)
                throw new ArgumentOutOfRangeException(nameof(pattern), "El intervalo debe ser mayor o igual a 1.");

            if (pattern.EndDate is not null && pattern.OccurrenceCount is not null)
                throw new ArgumentException("El fin es por fecha o por cantidad, no ambos.", nameof(pattern));

            if (pattern.EndDate is { } endDate && endDate < pattern.StartDate)
                throw new ArgumentException("El fin no puede ser anterior a \"Comienza el\".", nameof(pattern));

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
            StartDate = pattern.StartDate;
            Interval = isOnce ? 1 : pattern.Interval;
            DaysOfWeek = daysOfWeek;
            DaysOfMonth = daysOfMonth;
            EndDate = isOnce ? null : pattern.EndDate;
            OccurrenceCount = isOnce ? null : pattern.OccurrenceCount;
        }
    }
}
