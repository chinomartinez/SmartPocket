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
    /// </summary>
    public sealed record RecurrencePattern(
        RecurrenceFrequency Frequency,
        DateOnly FirstDueDate,
        int Interval = 1,
        IReadOnlyCollection<DayOfWeek>? DaysOfWeek = null,
        IReadOnlyCollection<int>? DaysOfMonth = null,
        DateOnly? EndDate = null,
        int? OccurrenceCount = null);
}
