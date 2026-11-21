namespace SmartPocket.Domain.RecurringTransactions
{
    /// <summary>
    /// Cálculo del calendario de una transacción recurrente.
    /// Es una función pura: no depende de la base de datos ni del reloj del sistema.
    /// </summary>
    public static class RecurrenceCalendar
    {
        /// <summary>
        /// Devuelve el próximo vencimiento mensual en la fecha indicada o posterior.
        /// El mes de referencia es el del primer vencimiento; si el día no existe en un mes,
        /// se ajusta al último día de ese mes.
        /// </summary>
        public static DateOnly NextMonthlyDueDate(DateOnly firstDueDate, int dayOfMonth, DateOnly today)
        {
            if (firstDueDate == default)
                throw new ArgumentException("El primer vencimiento debe ser una fecha válida.", nameof(firstDueDate));

            if (dayOfMonth is < 1 or > 31)
                throw new ArgumentOutOfRangeException(nameof(dayOfMonth), "El día del mes debe estar entre 1 y 31.");

            if (firstDueDate >= today)
                return firstDueDate;

            var month = new DateOnly(firstDueDate.Year, firstDueDate.Month, 1);

            while (true)
            {
                var candidate = OccurrenceInMonth(month, dayOfMonth);

                if (candidate >= today)
                    return candidate;

                month = month.AddMonths(1);
            }
        }

        private static DateOnly OccurrenceInMonth(DateOnly month, int dayOfMonth)
        {
            var day = Math.Min(dayOfMonth, DateTime.DaysInMonth(month.Year, month.Month));

            return new DateOnly(month.Year, month.Month, day);
        }
    }
}
