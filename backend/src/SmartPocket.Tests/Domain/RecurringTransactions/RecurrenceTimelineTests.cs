using SmartPocket.Domain.RecurringTransactions;

namespace SmartPocket.Tests.Domain.RecurringTransactions
{
    public class RecurrenceTimelineTests
    {
        private static readonly RecurrencePattern MonthlyOn16 = new(
            RecurrenceFrequency.Monthly,
            new DateOnly(2026, 8, 10),
            DaysOfMonth: [16]);

        [Theory]
        [InlineData("2026-11-21", "2026-12-16")] // Lo anterior a hoy no aparece
        [InlineData("2026-11-16", "2026-11-16")] // El vencimiento de hoy es Programada
        [InlineData("2026-11-17", "2026-12-16")] // Ayer ya no es Programada
        public void Build_WithoutStoredOccurrences_ReturnsScheduledFromToday(string today, string expectedFirst)
        {
            // Act
            var result = RecurrenceTimeline.Build(MonthlyOn16, [], DateOnly.Parse(today))
                .Take(2)
                .ToList();

            // Assert
            Assert.Equal(DateOnly.Parse(expectedFirst), result[0].DueDate);
            Assert.All(result, x => Assert.Equal(OccurrenceStatus.Scheduled, x.Status));
        }

        [Fact]
        public void Build_WithStoredOccurrences_KeepsThemInTheirDateAndReplacesTheCalendarDate()
        {
            // Arrange
            var today = new DateOnly(2026, 11, 21);
            TimelineOccurrence[] stored =
            [
                new(new DateOnly(2026, 12, 16), OccurrenceStatus.Confirmed), // Resuelta por adelantado
                new(new DateOnly(2026, 11, 16), OccurrenceStatus.Pending), // Vencida
                new(new DateOnly(2026, 12, 20), OccurrenceStatus.Skipped), // Fuera del calendario actual
            ];

            // Act
            var result = RecurrenceTimeline.Build(MonthlyOn16, stored, today)
                .Take(5)
                .ToList();

            // Assert: solo la del 16/12 cae en el calendario desde hoy; la del 20/12 es lo que la regla
            // ya no genera (C10)
            TimelineOccurrence[] expected =
            [
                new(new DateOnly(2026, 11, 16), OccurrenceStatus.Pending),
                new(new DateOnly(2026, 12, 16), OccurrenceStatus.Confirmed) { IsInCalendar = true },
                new(new DateOnly(2026, 12, 20), OccurrenceStatus.Skipped),
                new(new DateOnly(2027, 1, 16), OccurrenceStatus.Scheduled),
                new(new DateOnly(2027, 2, 16), OccurrenceStatus.Scheduled),
            ];
            Assert.Equal(expected, result);
        }

        [Fact]
        public void Build_WhenTheCalendarEnded_ReturnsOnlyStoredOccurrences()
        {
            // Arrange
            var pattern = new RecurrencePattern(RecurrenceFrequency.Once, new DateOnly(2026, 11, 10));
            TimelineOccurrence[] stored = [new(new DateOnly(2026, 11, 10), OccurrenceStatus.Pending)];

            // Act
            var result = RecurrenceTimeline.Build(pattern, stored, new DateOnly(2026, 11, 21)).ToList();

            // Assert
            Assert.Equal(stored, result);
        }

        [Theory]
        [InlineData("2026-03-16", "2026-04-15", "2026-12-15")] // Editada después del 15/03: el 15/03 no se genera
        [InlineData("2026-03-13", "2026-03-15", "2026-11-15")] // Editada antes del 15/03
        public void Build_WithCountAndStoredOutOfTheCalendar_LeavesNMinusTheStored(
            string today,
            string expectedFirst,
            string expectedLast)
        {
            // Arrange: día 10, 12 veces desde el 09/01, con 3 guardadas; se cambia al día 15 sin tocar
            // "Comienza el" (ticket 11)
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Monthly,
                new DateOnly(2026, 1, 9),
                DaysOfMonth: [15],
                OccurrenceCount: 12);
            TimelineOccurrence[] stored =
            [
                new(new DateOnly(2026, 1, 10), OccurrenceStatus.Confirmed),
                new(new DateOnly(2026, 2, 10), OccurrenceStatus.Skipped),
                new(new DateOnly(2026, 3, 10), OccurrenceStatus.Pending),
            ];

            // Act
            var result = RecurrenceTimeline.Build(pattern, stored, DateOnly.Parse(today)).ToList();

            // Assert: 3 guardadas + 9 Programadas, las próximas fechas desde hoy
            Assert.Equal(stored, result.Take(3));
            var scheduled = result.Skip(3).ToList();
            Assert.Equal(9, scheduled.Count);
            Assert.All(scheduled, x => Assert.Equal(OccurrenceStatus.Scheduled, x.Status));
            Assert.Equal(DateOnly.Parse(expectedFirst), scheduled[0].DueDate);
            Assert.Equal(DateOnly.Parse(expectedLast), scheduled[^1].DueDate);
        }

        [Fact]
        public void Build_WithCountAndStoredInAndOutOfTheCalendar_LeavesNoGap()
        {
            // Arrange: día 15, 12 veces desde el 09/01; guardadas del día 10 (enero a marzo) y del 15
            // (marzo a mayo); hoy es 20/05
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Monthly,
                new DateOnly(2026, 1, 9),
                DaysOfMonth: [15],
                OccurrenceCount: 12);
            TimelineOccurrence[] stored =
            [
                new(new DateOnly(2026, 1, 10), OccurrenceStatus.Confirmed),
                new(new DateOnly(2026, 2, 10), OccurrenceStatus.Confirmed),
                new(new DateOnly(2026, 3, 10), OccurrenceStatus.Confirmed),
                new(new DateOnly(2026, 3, 15), OccurrenceStatus.Confirmed),
                new(new DateOnly(2026, 4, 15), OccurrenceStatus.Confirmed),
                new(new DateOnly(2026, 5, 15), OccurrenceStatus.Confirmed),
            ];

            // Act
            var result = RecurrenceTimeline.Build(pattern, stored, new DateOnly(2026, 5, 20)).ToList();

            // Assert: 6 guardadas + 6 Programadas, del 15/06 al 15/11, sin hueco
            Assert.Equal(
                Enumerable.Range(6, 6).Select(month => new DateOnly(2026, month, 15)),
                result.Skip(6).Select(x => x.DueDate));
        }

        [Fact]
        public void Build_WithCountAndDatesWithoutStoredInThePast_DoesNotStretch()
        {
            // Arrange: día 5, 12 veces desde el 01/01; se pagaron enero a marzo y la regla no generó
            // abril a junio (por ejemplo, estuvo cancelada); hoy es 20/06
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Monthly,
                new DateOnly(2026, 1, 1),
                DaysOfMonth: [5],
                OccurrenceCount: 12);
            TimelineOccurrence[] stored =
            [
                new(new DateOnly(2026, 1, 5), OccurrenceStatus.Confirmed),
                new(new DateOnly(2026, 2, 5), OccurrenceStatus.Confirmed),
                new(new DateOnly(2026, 3, 5), OccurrenceStatus.Confirmed),
            ];

            // Act
            var result = RecurrenceTimeline.Build(pattern, stored, new DateOnly(2026, 6, 20)).ToList();

            // Assert: sigue su curso, del 05/07 al 05/12 (la fecha 12 del patrón)
            Assert.Equal(
                Enumerable.Range(7, 6).Select(month => new DateOnly(2026, month, 5)),
                result.Skip(3).Select(x => x.DueDate));
        }

        [Fact]
        public void Build_WithCountAndStoredBeforeTheStartDate_TheyDoNotCount()
        {
            // Arrange: el mismo cambio, pero "Comienza el" pasa a hoy, 13/03
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Monthly,
                new DateOnly(2026, 3, 13),
                DaysOfMonth: [15],
                OccurrenceCount: 12);
            TimelineOccurrence[] stored =
            [
                new(new DateOnly(2026, 1, 10), OccurrenceStatus.Confirmed),
                new(new DateOnly(2026, 2, 10), OccurrenceStatus.Confirmed),
                new(new DateOnly(2026, 3, 10), OccurrenceStatus.Pending),
            ];

            // Act
            var result = RecurrenceTimeline.Build(pattern, stored, new DateOnly(2026, 3, 13)).ToList();

            // Assert: 3 guardadas + 12 Programadas, del 15/03/2026 al 15/02/2027
            Assert.Equal(15, result.Count);
            Assert.Equal(new DateOnly(2026, 3, 15), result[3].DueDate);
            Assert.Equal(new DateOnly(2027, 2, 15), result[^1].DueDate);
        }

        [Fact]
        public void Build_WithCountAndStoredInTheCalendar_TheyKeepTheirPlace()
        {
            // Arrange: el 05/06 ya pagado, "Comienza el" 05/06, 13 veces (C9); hoy es 10/06
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Monthly,
                new DateOnly(2026, 6, 5),
                DaysOfMonth: [5],
                OccurrenceCount: 13);
            TimelineOccurrence[] stored = [new(new DateOnly(2026, 6, 5), OccurrenceStatus.Confirmed)];

            // Act
            var result = RecurrenceTimeline.Build(pattern, stored, new DateOnly(2026, 6, 10)).ToList();

            // Assert: el 05/06 + 12 Programadas, del 05/07/2026 al 05/06/2027
            Assert.Equal(13, result.Count);
            Assert.Equal(new DateOnly(2026, 7, 5), result[1].DueDate);
            Assert.Equal(new DateOnly(2027, 6, 5), result[^1].DueDate);
        }

        [Fact]
        public void Summarize_WithScheduledLeft_IsActiveWithTheNextOccurrence()
        {
            // Act
            var result = RecurrenceTimeline.Summarize(MonthlyOn16, [], new DateOnly(2026, 11, 21));

            // Assert
            Assert.Equal(new RuleTimelineSummary(RecurringTransactionStatus.Active, new DateOnly(2026, 12, 16), 0), result);
        }

        [Theory]
        [InlineData(OccurrenceStatus.Confirmed)]
        [InlineData(OccurrenceStatus.Skipped)]
        public void Summarize_WithOnceResolvedInAdvance_IsFinished(OccurrenceStatus resolved)
        {
            // Arrange: la patente vence el 10/12 y ya se resolvió hoy, 21/11
            var pattern = new RecurrencePattern(RecurrenceFrequency.Once, new DateOnly(2026, 12, 10));
            TimelineOccurrence[] stored = [new(new DateOnly(2026, 12, 10), resolved)];

            // Act
            var result = RecurrenceTimeline.Summarize(pattern, stored, new DateOnly(2026, 11, 21));

            // Assert
            Assert.Equal(new RuleTimelineSummary(RecurringTransactionStatus.Finished, null, 0), result);
        }

        [Fact]
        public void Summarize_WhenTheCalendarEndedWithOverdue_IsActiveWithoutNextOccurrence()
        {
            // Arrange: mensual día 16 hasta el 20/11; hoy es 21/11
            var pattern = MonthlyOn16 with { EndDate = new DateOnly(2026, 11, 20) };
            TimelineOccurrence[] stored =
            [
                new(new DateOnly(2026, 11, 16), OccurrenceStatus.Pending),
                new(new DateOnly(2026, 10, 16), OccurrenceStatus.Pending),
                new(new DateOnly(2026, 9, 16), OccurrenceStatus.Confirmed),
            ];

            // Act
            var result = RecurrenceTimeline.Summarize(pattern, stored, new DateOnly(2026, 11, 21));

            // Assert
            Assert.Equal(new RuleTimelineSummary(RecurringTransactionStatus.Active, null, 2), result);
        }

        [Fact]
        public void Summarize_WithOverdueAndScheduled_TheNextOccurrenceIsTheScheduledOne()
        {
            // Arrange: Internet, mensual día 16, con el 16/12 sin pagar; hoy es 01/01/2027
            TimelineOccurrence[] stored = [new(new DateOnly(2026, 12, 16), OccurrenceStatus.Pending)];

            // Act
            var result = RecurrenceTimeline.Summarize(MonthlyOn16, stored, new DateOnly(2027, 1, 1));

            // Assert: la próxima es el 16/01, no la Vencida
            Assert.Equal(new RuleTimelineSummary(RecurringTransactionStatus.Active, new DateOnly(2027, 1, 16), 1), result);
        }

        [Fact]
        public void Summarize_WithOverdueAndAPendingToday_TheNextOccurrenceIsToday()
        {
            // Arrange: mensual día 16, con el 16/11 sin pagar y el de hoy (16/12) guardado sin resolver
            TimelineOccurrence[] stored =
            [
                new(new DateOnly(2026, 11, 16), OccurrenceStatus.Pending),
                new(new DateOnly(2026, 12, 16), OccurrenceStatus.Pending),
            ];

            // Act
            var result = RecurrenceTimeline.Summarize(MonthlyOn16, stored, new DateOnly(2026, 12, 16));

            // Assert
            Assert.Equal(new RuleTimelineSummary(RecurringTransactionStatus.Active, new DateOnly(2026, 12, 16), 1), result);
        }

        [Fact]
        public void Summarize_WhenEverythingIsResolved_IsFinished()
        {
            // Arrange: mensual día 16 con 3 vencimientos (16/08, 16/09 y 16/10); hoy es 21/11
            var pattern = MonthlyOn16 with { OccurrenceCount = 3 };
            TimelineOccurrence[] stored =
            [
                new(new DateOnly(2026, 8, 16), OccurrenceStatus.Confirmed),
                new(new DateOnly(2026, 9, 16), OccurrenceStatus.Skipped),
                new(new DateOnly(2026, 10, 16), OccurrenceStatus.Confirmed),
            ];

            // Act
            var result = RecurrenceTimeline.Summarize(pattern, stored, new DateOnly(2026, 11, 21));

            // Assert
            Assert.Equal(new RuleTimelineSummary(RecurringTransactionStatus.Finished, null, 0), result);
        }

        [Fact]
        public void Build_WithACancellationDate_HasNoScheduledAfterItAndKeepsWhatWasResolvedInAdvance()
        {
            // Arrange: mensual día 16, cancelada el 21/11; el 16/01 se pagó por adelantado. Hoy es 25/11
            TimelineOccurrence[] stored =
            [
                new(new DateOnly(2026, 11, 16), OccurrenceStatus.Pending),
                new(new DateOnly(2027, 1, 16), OccurrenceStatus.Confirmed),
            ];

            // Act
            var result = RecurrenceTimeline.Build(MonthlyOn16, stored, new DateOnly(2026, 11, 25), new DateOnly(2026, 11, 21))
                .ToList();

            // Assert: la Vencida y el pago quedan; el pago ya no está en el calendario (C10)
            Assert.Equal(
                [
                    new TimelineOccurrence(new DateOnly(2026, 11, 16), OccurrenceStatus.Pending),
                    new TimelineOccurrence(new DateOnly(2027, 1, 16), OccurrenceStatus.Confirmed),
                ],
                result);
            Assert.All(result, x => Assert.False(x.IsInCalendar));
        }

        [Fact]
        public void Summarize_WithACancellationDate_IsCancelledWithoutNextOccurrence()
        {
            // Arrange: mensual día 16, cancelada hoy (21/11) con una Vencida
            TimelineOccurrence[] stored = [new(new DateOnly(2026, 11, 16), OccurrenceStatus.Pending)];
            var today = new DateOnly(2026, 11, 21);

            // Act
            var result = RecurrenceTimeline.Summarize(MonthlyOn16, stored, today, cancelledOn: today);

            // Assert
            Assert.Equal(new RuleTimelineSummary(RecurringTransactionStatus.Cancelled, null, 1), result);
        }

        [Fact]
        public void Summarize_CancelledOnADueDate_TheNextOccurrenceIsTheTodayPending()
        {
            // Arrange: mensual día 16, cancelada hoy (16/12) con la Pendiente de hoy guardada al procesar
            TimelineOccurrence[] stored = [new(new DateOnly(2026, 12, 16), OccurrenceStatus.Pending)];
            var today = new DateOnly(2026, 12, 16);

            // Act
            var result = RecurrenceTimeline.Summarize(MonthlyOn16, stored, today, cancelledOn: today);

            // Assert: hasta mañana, cuando pasa a ser una Vencida
            Assert.Equal(new RuleTimelineSummary(RecurringTransactionStatus.Cancelled, today, 0), result);
        }
    }
}
