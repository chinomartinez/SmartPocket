namespace SmartPocket.Domain.RecurringTransactions
{
    /// <summary>
    /// Ocurrencia de la línea de tiempo de una regla, con su estado.
    /// </summary>
    public sealed record TimelineOccurrence(DateOnly DueDate, OccurrenceStatus Status)
    {
        /// <summary>
        /// Una guardada que cae en una fecha del calendario actual. Se calcula desde hoy: las
        /// anteriores a hoy quedan en false. Una guardada de hoy en adelante que no está en el
        /// calendario es lo que la regla ya no genera (C10).
        /// </summary>
        public bool IsInCalendar { get; init; }
    }

    /// <summary>
    /// Resumen de la línea de tiempo de una regla, para el listado de reglas.
    /// </summary>
    /// <param name="NextOccurrenceDate">
    /// Próxima ocurrencia: la Pendiente de hoy o la Programada más cercana desde hoy. Las Vencidas no
    /// cuentan (se cuentan en <paramref name="OverdueCount"/>). null si no le queda ninguna desde hoy.
    /// </param>
    /// <param name="OverdueCount">Cantidad de Pendientes con fecha anterior a hoy.</param>
    public sealed record RuleTimelineSummary(
        RecurringTransactionStatus Status,
        DateOnly? NextOccurrenceDate,
        int OverdueCount);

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
        /// <para>
        /// Con "Después de N veces", <paramref name="stored"/> tiene que traer todas las guardadas desde
        /// "Comienza el", también las resueltas anteriores a hoy: cuentan para el fin (ver <see cref="DueDates"/>).
        /// </para>
        /// <para>
        /// Con <paramref name="cancelledOn"/>, el calendario termina en la fecha de cancelación: no hay
        /// Programadas posteriores, y lo guardado después (resuelto por adelantado) sigue apareciendo,
        /// pero ya no está en el calendario (H9, C10).
        /// </para>
        /// </summary>
        public static IEnumerable<TimelineOccurrence> Build(
            RecurrencePattern pattern,
            IEnumerable<TimelineOccurrence> stored,
            DateOnly today,
            DateOnly? cancelledOn = null)
        {
            ArgumentNullException.ThrowIfNull(stored);

            var storedByDate = stored.OrderBy(x => x.DueDate).ToList();
            var calendar = DueDates(pattern, storedByDate.Select(x => x.DueDate).ToHashSet(), today);

            if (cancelledOn is { } lastDate)
                calendar = calendar.TakeWhile(date => date <= lastDate);

            return Merge(calendar, storedByDate, today);
        }

        /// <summary>
        /// Las fechas del calendario que la regla todavía tiene, dadas sus ocurrencias guardadas.
        /// <para>
        /// Con "Después de N veces" (ticket 11): las fechas con ocurrencia guardada quedan siempre; de las
        /// demás, solo las que son iguales o posteriores a <paramref name="availableFrom"/>, como mucho
        /// N − S, donde S son las guardadas desde "Comienza el" (también las que no caen en el
        /// calendario actual; las anteriores no cuentan). Nunca pasan de la fecha N del calendario: los
        /// meses sin nada guardado (el hueco) no estiran la regla, y lo guardado no deja huecos.
        /// </para>
        /// Sin fin por cantidad, es el calendario tal cual.
        /// </summary>
        /// <param name="availableFrom">Desde qué fecha puede tener fechas sin guardar: hoy en la línea de
        /// tiempo y la fecha desde la que genera en el job.</param>
        public static IEnumerable<DateOnly> DueDates(
            RecurrencePattern pattern,
            IReadOnlySet<DateOnly> storedDueDates,
            DateOnly availableFrom)
        {
            ArgumentNullException.ThrowIfNull(storedDueDates);

            var calendar = RecurrenceCalendar.Occurrences(pattern);

            if (pattern.OccurrenceCount is not { } occurrenceCount)
                return calendar;

            var storedCount = storedDueDates.Count(date => date >= pattern.StartDate);

            return WithinTheCount(calendar, storedDueDates, availableFrom, occurrenceCount - storedCount);
        }

        private static IEnumerable<DateOnly> WithinTheCount(
            IEnumerable<DateOnly> calendar,
            IReadOnlySet<DateOnly> storedDueDates,
            DateOnly availableFrom,
            int remaining)
        {
            foreach (var date in calendar)
            {
                if (storedDueDates.Contains(date))
                {
                    yield return date;
                    continue;
                }

                if (date < availableFrom || remaining <= 0)
                    continue;

                remaining--;
                yield return date;
            }
        }

        /// <summary>
        /// Resume la línea de tiempo de una regla: su estado, su próxima ocurrencia (la Pendiente de
        /// hoy o la Programada más cercana desde hoy; nunca una Vencida) y su cantidad de Vencidas. La
        /// regla está Cancelada si tiene fecha de cancelación; si no, Activa si le queda alguna
        /// Programada o Pendiente, también una Vencida, y si tampoco, Finalizada (C7). Una Activa que
        /// solo tiene Vencidas no tiene próxima ocurrencia.
        /// </summary>
        public static RuleTimelineSummary Summarize(
            RecurrencePattern pattern,
            IEnumerable<TimelineOccurrence> stored,
            DateOnly today,
            DateOnly? cancelledOn = null)
        {
            var storedList = stored.ToList();

            // Lo de hoy sin resolver o lo próximo Programado: las Vencidas solo se cuentan.
            var next = Build(pattern, storedList, today, cancelledOn)
                .FirstOrDefault(x => x.DueDate >= today
                    && x.Status is OccurrenceStatus.Scheduled or OccurrenceStatus.Pending);

            var overdueCount = storedList.Count(x => x.Status == OccurrenceStatus.Pending && x.DueDate < today);

            // Una Vencida también deja la regla Activa.
            var status = cancelledOn is not null ? RecurringTransactionStatus.Cancelled
                : next is not null || overdueCount > 0 ? RecurringTransactionStatus.Active
                : RecurringTransactionStatus.Finished;

            return new RuleTimelineSummary(status, next?.DueDate, overdueCount);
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
                    yield return stored[index++] with { IsInCalendar = false };

                if (index < stored.Count && stored[index].DueDate == date)
                {
                    yield return stored[index++] with { IsInCalendar = true };
                    continue;
                }

                yield return new TimelineOccurrence(date, OccurrenceStatus.Scheduled);
            }

            while (index < stored.Count)
                yield return stored[index++] with { IsInCalendar = false };
        }
    }
}
