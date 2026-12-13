namespace SmartPocket.Domain.RecurringTransactions
{
    /// <summary>
    /// Cálculo del calendario de una transacción recurrente (ADR-0006).
    /// Es una función pura: no depende de la base de datos ni del reloj del sistema.
    /// </summary>
    public static class RecurrenceCalendar
    {
        /// <summary>
        /// Devuelve todas las ocurrencias del patrón en orden, desde "Comienza el",
        /// respetando el fin por fecha o por cantidad. Sin fin, la secuencia termina en la
        /// fecha máxima representable.
        /// </summary>
        public static IEnumerable<DateOnly> Occurrences(RecurrencePattern pattern)
        {
            ArgumentNullException.ThrowIfNull(pattern);

            if (pattern.StartDate == default)
                throw new ArgumentException("El primer vencimiento debe ser una fecha válida.", nameof(pattern));

            // El intervalo no aplica a la frecuencia única (ADR-0006)
            if (pattern.Frequency != RecurrenceFrequency.Once && pattern.Interval < 1)
                throw new ArgumentOutOfRangeException(nameof(pattern), "El intervalo debe ser mayor o igual a 1.");

            return OccurrencesIterator(pattern);
        }

        /// <summary>
        /// Devuelve el próximo vencimiento en la fecha indicada o posterior; null si la
        /// transacción recurrente ya no tiene ocurrencias.
        /// </summary>
        public static DateOnly? NextDueDate(RecurrencePattern pattern, DateOnly today)
        {
            foreach (var date in Occurrences(pattern))
            {
                if (date >= today)
                    return date;
            }

            return null;
        }

        /// <summary>
        /// Devuelve hasta <paramref name="count"/> ocurrencias en la fecha indicada o posterior.
        /// </summary>
        public static IReadOnlyList<DateOnly> Upcoming(RecurrencePattern pattern, DateOnly today, int count)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(count);

            return Occurrences(pattern)
                .Where(date => date >= today)
                .Take(count)
                .ToList();
        }

        /// <summary>
        /// Devuelve el primer vencimiento del patrón; null si entre "Comienza el" y el fin no hay
        /// ningún vencimiento (patrón sin fechas).
        /// </summary>
        public static DateOnly? FirstDueDate(RecurrencePattern pattern)
        {
            foreach (var date in Occurrences(pattern))
                return date;

            return null;
        }

        private static IEnumerable<DateOnly> OccurrencesIterator(RecurrencePattern pattern)
        {
            var generated = 0;

            foreach (var date in Unbounded(pattern))
            {
                if (pattern.EndDate is { } endDate && date > endDate)
                    yield break;

                if (pattern.OccurrenceCount is { } occurrenceCount && generated >= occurrenceCount)
                    yield break;

                generated++;
                yield return date;
            }
        }

        private static IEnumerable<DateOnly> Unbounded(RecurrencePattern pattern)
        {
            return pattern.Frequency switch
            {
                RecurrenceFrequency.Once => [pattern.StartDate],
                RecurrenceFrequency.Daily => Daily(pattern.StartDate, pattern.Interval),
                RecurrenceFrequency.Weekly => Weekly(pattern.StartDate, pattern.Interval, pattern.DaysOfWeek ?? []),
                RecurrenceFrequency.Monthly => Monthly(pattern.StartDate, pattern.Interval, pattern.DaysOfMonth ?? []),
                RecurrenceFrequency.Yearly => Yearly(pattern.StartDate, pattern.Interval),
                _ => throw new ArgumentOutOfRangeException(nameof(pattern), "Frecuencia no soportada."),
            };
        }

        private static IEnumerable<DateOnly> Daily(DateOnly startDate, int interval)
        {
            for (var dayNumber = (long)startDate.DayNumber;
                 dayNumber <= DateOnly.MaxValue.DayNumber;
                 dayNumber += interval)
            {
                yield return DateOnly.FromDayNumber((int)dayNumber);
            }
        }

        private static IEnumerable<DateOnly> Weekly(
            DateOnly startDate,
            int interval,
            IReadOnlyCollection<DayOfWeek> daysOfWeek)
        {
            // Offsets desde el lunes: la semana va de lunes a domingo.
            var offsets = daysOfWeek
                .Select(day => ((int)day + 6) % 7)
                .Distinct()
                .Order()
                .ToList();

            if (offsets.Count == 0)
                yield break;

            // El "cada N" se cuenta desde la semana del primer vencimiento (H12): el primer día
            // elegido a partir de "Comienza el", que puede caer en la semana siguiente.
            var startOffset = ((int)startDate.DayOfWeek + 6) % 7;
            var firstOffset = offsets.FirstOrDefault(offset => offset >= startOffset, offsets[0] + 7);
            var mondayDayNumber = (long)startDate.DayNumber - startOffset + (firstOffset >= 7 ? 7 : 0);

            for (var weekStart = mondayDayNumber;
                 weekStart <= DateOnly.MaxValue.DayNumber;
                 weekStart += 7L * interval)
            {
                foreach (var offset in offsets)
                {
                    var dayNumber = weekStart + offset;

                    if (dayNumber > DateOnly.MaxValue.DayNumber)
                        yield break;

                    if (dayNumber >= startDate.DayNumber)
                        yield return DateOnly.FromDayNumber((int)dayNumber);
                }
            }
        }

        private static IEnumerable<DateOnly> Monthly(
            DateOnly startDate,
            int interval,
            IReadOnlyCollection<int> daysOfMonth)
        {
            var days = daysOfMonth.Where(IsValidDayOfMonth).ToList();

            if (days.Count == 0)
                yield break;

            // El "cada N" se cuenta desde el mes del primer vencimiento (H12): si en el mes de
            // "Comienza el" no queda ningún día elegido, el primer vencimiento cae en el siguiente.
            var hasDueDateInStartMonth = days
                .Any(day => AdjustToMonth(startDate.Year, startDate.Month, day) >= startDate);

            var isLastMonth = startDate.Year == DateOnly.MaxValue.Year && startDate.Month == 12;

            var firstMonth = hasDueDateInStartMonth || isLastMonth
                ? startDate
                : new DateOnly(startDate.Year, startDate.Month, 1).AddMonths(1);

            foreach (var (year, month) in Months(firstMonth, interval))
            {
                var dates = days
                    .Select(day => AdjustToMonth(year, month, day))
                    .Where(date => date >= startDate)
                    .Distinct()
                    .Order();

                foreach (var date in dates)
                    yield return date;
            }
        }

        private static IEnumerable<DateOnly> Yearly(DateOnly startDate, int interval)
        {
            for (long year = startDate.Year; year <= DateOnly.MaxValue.Year; year += interval)
            {
                yield return AdjustToMonth((int)year, startDate.Month, startDate.Day);
            }
        }

        private static IEnumerable<(int Year, int Month)> Months(DateOnly startDate, int interval)
        {
            var maxIndex = (long)DateOnly.MaxValue.Year * 12 + DateOnly.MaxValue.Month - 1;

            for (var index = (long)startDate.Year * 12 + startDate.Month - 1;
                 index <= maxIndex;
                 index += interval)
            {
                yield return ((int)(index / 12), (int)(index % 12) + 1);
            }
        }

        private static bool IsValidDayOfMonth(int day) => day is >= 1 and <= 31;

        /// <summary>
        /// Si el día no existe en el mes, se usa el último día del mes.
        /// </summary>
        private static DateOnly AdjustToMonth(int year, int month, int day)
        {
            return new DateOnly(year, month, Math.Min(day, DateTime.DaysInMonth(year, month)));
        }
    }
}
