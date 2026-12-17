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
        public void Summarize_WhenTheCalendarEndedWithOverdue_IsActiveWithTheOldestOverdue()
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
            Assert.Equal(new RuleTimelineSummary(RecurringTransactionStatus.Active, new DateOnly(2026, 10, 16), 2), result);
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
    }
}
