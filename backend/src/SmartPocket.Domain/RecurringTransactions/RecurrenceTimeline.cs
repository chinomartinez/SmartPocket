namespace SmartPocket.Domain.RecurringTransactions
{
    /// <summary>
    /// Ocurrencia de la línea de tiempo de una regla, con su estado.
    /// </summary>
    public sealed record TimelineOccurrence(DateOnly DueDate, OccurrenceStatus Status);

    /// <summary>
    /// Línea de tiempo de una regla: combina el calendario con las ocurrencias guardadas.
    /// Es una función pura: no depende de la base de datos ni del reloj del sistema.
    /// </summary>
    public static class RecurrenceTimeline
    {
        /// <summary>
        /// Devuelve las ocurrencias de la regla en orden de fecha.
        /// <list type="bullet">
        /// <item>Una fecha del calendario igual o posterior a hoy y sin ocurrencia guardada es Programada.</item>
        /// <item>Una ocurrencia guardada aparece siempre en su fecha, esté o no en el calendario actual,
        /// y ocupa el lugar de la fecha del calendario (C9, C10).</item>
        /// </list>
        /// Sin fin, la secuencia es tan larga como el calendario: quien la usa debe cortarla.
        /// </summary>
        public static IEnumerable<TimelineOccurrence> Build(
            RecurrencePattern pattern,
            IEnumerable<TimelineOccurrence> stored,
            DateOnly today)
        {
            ArgumentNullException.ThrowIfNull(stored);

            var calendar = RecurrenceCalendar.Occurrences(pattern);
            var storedByDate = stored.OrderBy(x => x.DueDate).ToList();

            return Merge(calendar, storedByDate, today);
        }

        private static IEnumerable<TimelineOccurrence> Merge(
            IEnumerable<DateOnly> calendar,
            List<TimelineOccurrence> stored,
            DateOnly today)
        {
            var index = 0;

            foreach (var date in calendar.SkipWhile(date => date < today))
            {
                while (index < stored.Count && stored[index].DueDate < date)
                    yield return stored[index++];

                if (index < stored.Count && stored[index].DueDate == date)
                {
                    yield return stored[index++];
                    continue;
                }

                yield return new TimelineOccurrence(date, OccurrenceStatus.Scheduled);
            }

            while (index < stored.Count)
                yield return stored[index++];
        }
    }
}
