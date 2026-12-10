using SmartPocket.Domain.RecurringTransactions;

namespace SmartPocket.Features.RecurringTransactions.Shared
{
    /// <summary>
    /// Campos del patrón de recurrencia que comparten la creación y el preview.
    /// </summary>
    public interface IRecurrencePatternFields
    {
        RecurrenceFrequency Frequency { get; }
        int Interval { get; }
        List<DayOfWeek> DaysOfWeek { get; }
        List<int> DaysOfMonth { get; }
        DateOnly FirstDueDate { get; }
        DateOnly? EndDate { get; }
        int? OccurrenceCount { get; }
    }

    public static class RecurrencePatternFieldsExtensions
    {
        public static RecurrencePattern ToPattern(this IRecurrencePatternFields fields)
        {
            return new RecurrencePattern(
                fields.Frequency,
                fields.FirstDueDate,
                fields.Interval,
                fields.DaysOfWeek,
                fields.DaysOfMonth,
                fields.EndDate,
                fields.OccurrenceCount);
        }
    }
}
