namespace SmartPocket.Domain.RecurringTransactions
{
    /// <summary>
    /// Cálculo del calendario de una transacción recurrente (ADR-0003).
    /// Es una función pura: no depende de la base de datos ni del reloj del sistema.
    /// </summary>
    public static class RecurrenceCalendar
    {
        /// <summary>
        /// Devuelve todas las ocurrencias del patrón en orden, desde el primer vencimiento,
        /// respetando el fin por fecha o por cantidad. Sin fin, la secuencia termina en la
        /// fecha máxima representable.
        /// </summary>
        public static IEnumerable<DateOnly> Occurrences(RecurrencePattern pattern)
        {
            ArgumentNullException.ThrowIfNull(pattern);

            if (pattern.FirstDueDate == default)
                throw new ArgumentException("El primer vencimiento debe ser una fecha válida.", nameof(pattern));

            // El intervalo no aplica a la frecuencia única (ADR-0003)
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
        /// Indica si el primer vencimiento cae en uno de los días elegidos del patrón,
        /// considerando el ajuste a fin de mes en la frecuencia mensual.
        /// </summary>
        public static bool IncludesFirstDueDate(RecurrencePattern pattern)
        {
            ArgumentNullException.ThrowIfNull(pattern);

            var first = pattern.FirstDueDate;

            return pattern.Frequency switch
            {
                RecurrenceFrequency.Weekly => (pattern.DaysOfWeek ?? []).Contains(first.DayOfWeek),
                RecurrenceFrequency.Monthly => (pattern.DaysOfMonth ?? [])
                    .Where(IsValidDayOfMonth)
                    .Any(day => AdjustToMonth(first.Year, first.Month, day) == first),
                _ => true,
            };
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
                RecurrenceFrequency.Once => [pattern.FirstDueDate],
                RecurrenceFrequency.Daily => Daily(pattern.FirstDueDate, pattern.Interval),
                RecurrenceFrequency.Weekly => Weekly(pattern.FirstDueDate, pattern.Interval, pattern.DaysOfWeek ?? []),
                RecurrenceFrequency.Monthly => Monthly(pattern.FirstDueDate, pattern.Interval, pattern.DaysOfMonth ?? []),
                RecurrenceFrequency.Yearly => Yearly(pattern.FirstDueDate, pattern.Interval),
                _ => throw new ArgumentOutOfRangeException(nameof(pattern), "Frecuencia no soportada."),
            };
        }

        private static IEnumerable<DateOnly> Daily(DateOnly firstDueDate, int interval)
        {
            for (var dayNumber = (long)firstDueDate.DayNumber;
                 dayNumber <= DateOnly.MaxValue.DayNumber;
                 dayNumber += interval)
            {
                yield return DateOnly.FromDayNumber((int)dayNumber);
            }
        }

        private static IEnumerable<DateOnly> Weekly(
            DateOnly firstDueDate,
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

            var mondayDayNumber = (long)firstDueDate.DayNumber - ((int)firstDueDate.DayOfWeek + 6) % 7;

            for (var weekStart = mondayDayNumber;
                 weekStart <= DateOnly.MaxValue.DayNumber;
                 weekStart += 7L * interval)
            {
                foreach (var offset in offsets)
                {
                    var dayNumber = weekStart + offset;

                    if (dayNumber > DateOnly.MaxValue.DayNumber)
                        yield break;

                    if (dayNumber >= firstDueDate.DayNumber)
                        yield return DateOnly.FromDayNumber((int)dayNumber);
                }
            }
        }

        private static IEnumerable<DateOnly> Monthly(
            DateOnly firstDueDate,
            int interval,
            IReadOnlyCollection<int> daysOfMonth)
        {
            var days = daysOfMonth.Where(IsValidDayOfMonth).ToList();

            if (days.Count == 0)
                yield break;

            foreach (var (year, month) in Months(firstDueDate, interval))
            {
                var dates = days
                    .Select(day => AdjustToMonth(year, month, day))
                    .Where(date => date >= firstDueDate)
                    .Distinct()
                    .Order();

                foreach (var date in dates)
                    yield return date;
            }
        }

        private static IEnumerable<DateOnly> Yearly(DateOnly firstDueDate, int interval)
        {
            for (long year = firstDueDate.Year; year <= DateOnly.MaxValue.Year; year += interval)
            {
                yield return AdjustToMonth((int)year, firstDueDate.Month, firstDueDate.Day);
            }
        }

        private static IEnumerable<(int Year, int Month)> Months(DateOnly firstDueDate, int interval)
        {
            var maxIndex = (long)DateOnly.MaxValue.Year * 12 + DateOnly.MaxValue.Month - 1;

            for (var index = (long)firstDueDate.Year * 12 + firstDueDate.Month - 1;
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
