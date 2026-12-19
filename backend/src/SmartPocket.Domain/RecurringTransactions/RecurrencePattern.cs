namespace SmartPocket.Domain.RecurringTransactions
{
    /// <summary>
    /// Patrón de recurrencia: cuándo ocurre una transacción recurrente.
    /// <para>
    /// <see cref="DaysOfWeek"/> solo aplica a <see cref="RecurrenceFrequency.Weekly"/> y
    /// <see cref="DaysOfMonth"/> solo a <see cref="RecurrenceFrequency.Monthly"/>.
    /// El fin (<see cref="EndDate"/> u <see cref="OccurrenceCount"/>) es excluyente y no aplica a
    /// <see cref="RecurrenceFrequency.Once"/>.
    /// </para>
    /// <para>
    /// <see cref="StartDate"/> es "Comienza el" (ADR-0006): la fecha desde la que corre la regla.
    /// En diaria, anual y única es el primer vencimiento; en semanal y mensual el primer
    /// vencimiento es el primer día elegido a partir de esa fecha.
    /// </para>
    /// </summary>
    public sealed record RecurrencePattern(
        RecurrenceFrequency Frequency,
        DateOnly StartDate,
        int Interval = 1,
        IReadOnlyCollection<DayOfWeek>? DaysOfWeek = null,
        IReadOnlyCollection<int>? DaysOfMonth = null,
        DateOnly? EndDate = null,
        int? OccurrenceCount = null)
    {
        /// <summary>
        /// Si el calendario termina: la única, o con fin por fecha o por cantidad.
        /// </summary>
        public bool HasEnd => Frequency == RecurrenceFrequency.Once || EndDate is not null || OccurrenceCount is not null;
    }
}
