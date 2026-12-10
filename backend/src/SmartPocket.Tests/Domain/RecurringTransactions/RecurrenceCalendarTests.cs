using SmartPocket.Domain.RecurringTransactions;

namespace SmartPocket.Tests.Domain.RecurringTransactions
{
    public class RecurrenceCalendarTests
    {
        [Theory]
        [InlineData("2026-11-16", "2026-11-16", 16, "2026-11-16")] // Vence hoy
        [InlineData("2026-12-16", "2026-11-16", 16, "2026-12-16")] // Primer vencimiento futuro
        [InlineData("2026-08-16", "2026-09-16", 16, "2026-09-16")] // Vence hoy en un mes posterior
        [InlineData("2026-08-16", "2026-11-21", 16, "2026-12-16")] // El próximo mes
        [InlineData("2026-08-16", "2027-01-01", 16, "2027-01-16")] // Cruza el año
        [InlineData("2026-01-31", "2026-02-01", 31, "2026-02-28")] // Fin de mes no bisiesto
        [InlineData("2024-01-31", "2024-02-01", 31, "2024-02-29")] // Fin de mes bisiesto
        [InlineData("2026-01-31", "2026-03-01", 31, "2026-03-31")] // Vuelve al último día
        [InlineData("2026-01-30", "2026-02-01", 30, "2026-02-28")] // Día inexistente ajustado
        [InlineData("2024-01-29", "2025-02-01", 29, "2025-02-28")] // 29 en año no bisiesto
        [InlineData("2026-08-16", "2027-08-16", 16, "2027-08-16")] // Mismo día un año después
        public void NextDueDate_WithMonthlySingleDay_ReturnsExpectedDate(
            string firstDueDate,
            string today,
            int dayOfMonth,
            string expected)
        {
            // Arrange
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Monthly,
                DateOnly.Parse(firstDueDate),
                DaysOfMonth: [dayOfMonth]);

            // Act
            var result = RecurrenceCalendar.NextDueDate(pattern, DateOnly.Parse(today));

            // Assert
            Assert.Equal(DateOnly.Parse(expected), result);
        }

        [Theory]
        [InlineData("2026-12-15", "2026-12-01", "2026-12-15")] // Futuro
        [InlineData("2026-12-15", "2026-12-15", "2026-12-15")] // Vence hoy
        [InlineData("2026-12-15", "2026-12-16", null)] // Ya pasó: no hay próximo
        public void NextDueDate_WithOnce_ReturnsOnlyTheFirstDueDate(
            string firstDueDate,
            string today,
            string? expected)
        {
            // Arrange
            var pattern = new RecurrencePattern(RecurrenceFrequency.Once, DateOnly.Parse(firstDueDate));

            // Act
            var result = RecurrenceCalendar.NextDueDate(pattern, DateOnly.Parse(today));

            // Assert
            Assert.Equal(expected is null ? null : DateOnly.Parse(expected), result);
        }

        [Fact]
        public void Upcoming_WithOnce_ReturnsSingleDate()
        {
            // Arrange
            var pattern = new RecurrencePattern(RecurrenceFrequency.Once, new DateOnly(2026, 12, 15));

            // Act
            var result = RecurrenceCalendar.Upcoming(pattern, new DateOnly(2026, 12, 1), 3);

            // Assert
            Assert.Equal([new DateOnly(2026, 12, 15)], result);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Upcoming_WithOnceAndAnyInterval_IgnoresTheInterval(int interval)
        {
            // Arrange: el intervalo no aplica a la frecuencia única
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Once,
                new DateOnly(2026, 12, 15),
                Interval: interval);

            // Act
            var result = RecurrenceCalendar.Upcoming(pattern, new DateOnly(2026, 12, 1), 3);

            // Assert
            Assert.Equal([new DateOnly(2026, 12, 15)], result);
        }

        [Theory]
        [InlineData(1, "2026-12-30", "2026-12-31", "2027-01-01")]
        [InlineData(10, "2026-12-30", "2027-01-09", "2027-01-19")]
        public void Upcoming_WithDaily_AdvancesIntervalDays(
            int interval,
            string first,
            string second,
            string third)
        {
            // Arrange
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Daily,
                new DateOnly(2026, 12, 30),
                Interval: interval);

            // Act
            var result = RecurrenceCalendar.Upcoming(pattern, new DateOnly(2026, 12, 1), 3);

            // Assert
            Assert.Equal([DateOnly.Parse(first), DateOnly.Parse(second), DateOnly.Parse(third)], result);
        }

        [Fact]
        public void Upcoming_WithDailyAndPastFirstDueDate_StartsFromToday()
        {
            // Arrange
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Daily,
                new DateOnly(2026, 12, 1),
                Interval: 3);

            // Act
            var result = RecurrenceCalendar.Upcoming(pattern, new DateOnly(2026, 12, 8), 2);

            // Assert
            Assert.Equal([new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 13)], result);
        }

        [Fact]
        public void Upcoming_WithWeeklySeveralDays_ReturnsChosenDaysInOrder()
        {
            // Arrange: miércoles 2026-12-09, lunes-miércoles-viernes
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Weekly,
                new DateOnly(2026, 12, 9),
                DaysOfWeek: [DayOfWeek.Friday, DayOfWeek.Monday, DayOfWeek.Wednesday]);

            // Act
            var result = RecurrenceCalendar.Upcoming(pattern, new DateOnly(2026, 12, 1), 4);

            // Assert: el lunes de la primera semana es anterior al primer vencimiento y no se genera
            Assert.Equal(
                [
                    new DateOnly(2026, 12, 9),
                    new DateOnly(2026, 12, 11),
                    new DateOnly(2026, 12, 14),
                    new DateOnly(2026, 12, 16),
                ],
                result);
        }

        [Fact]
        public void Upcoming_WithEveryTwoWeeksAcrossMonths_SkipsAlternateWeeks()
        {
            // Arrange: lunes 2026-12-28, cada 2 semanas, lunes y domingo
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Weekly,
                new DateOnly(2026, 12, 28),
                Interval: 2,
                DaysOfWeek: [DayOfWeek.Monday, DayOfWeek.Sunday]);

            // Act
            var result = RecurrenceCalendar.Upcoming(pattern, new DateOnly(2026, 12, 1), 4);

            // Assert: el domingo cierra la semana de lunes a domingo
            Assert.Equal(
                [
                    new DateOnly(2026, 12, 28),
                    new DateOnly(2027, 1, 3),
                    new DateOnly(2027, 1, 11),
                    new DateOnly(2027, 1, 17),
                ],
                result);
        }

        [Fact]
        public void Upcoming_WithMonthlySeveralDays_ReturnsDaysInOrder()
        {
            // Arrange
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Monthly,
                new DateOnly(2026, 12, 15),
                DaysOfMonth: [15, 1]);

            // Act
            var result = RecurrenceCalendar.Upcoming(pattern, new DateOnly(2026, 12, 1), 3);

            // Assert
            Assert.Equal(
                [new DateOnly(2026, 12, 15), new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 15)],
                result);
        }

        [Fact]
        public void Upcoming_WithMonthlyDaysCollapsingAtMonthEnd_DeduplicatesThem()
        {
            // Arrange
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Monthly,
                new DateOnly(2027, 1, 30),
                DaysOfMonth: [30, 31]);

            // Act
            var result = RecurrenceCalendar.Upcoming(pattern, new DateOnly(2027, 1, 1), 5);

            // Assert
            Assert.Equal(
                [
                    new DateOnly(2027, 1, 30),
                    new DateOnly(2027, 1, 31),
                    new DateOnly(2027, 2, 28),
                    new DateOnly(2027, 3, 30),
                    new DateOnly(2027, 3, 31),
                ],
                result);
        }

        [Fact]
        public void Upcoming_WithEveryThreeMonths_AdvancesIntervalMonths()
        {
            // Arrange
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Monthly,
                new DateOnly(2026, 11, 30),
                Interval: 3,
                DaysOfMonth: [30]);

            // Act
            var result = RecurrenceCalendar.Upcoming(pattern, new DateOnly(2026, 11, 1), 3);

            // Assert
            Assert.Equal(
                [new DateOnly(2026, 11, 30), new DateOnly(2027, 2, 28), new DateOnly(2027, 5, 30)],
                result);
        }

        [Fact]
        public void Upcoming_WithYearlyOnLeapDay_AdjustsToLastDayOfFebruary()
        {
            // Arrange
            var pattern = new RecurrencePattern(RecurrenceFrequency.Yearly, new DateOnly(2024, 2, 29));

            // Act
            var result = RecurrenceCalendar.Upcoming(pattern, new DateOnly(2024, 1, 1), 5);

            // Assert
            Assert.Equal(
                [
                    new DateOnly(2024, 2, 29),
                    new DateOnly(2025, 2, 28),
                    new DateOnly(2026, 2, 28),
                    new DateOnly(2027, 2, 28),
                    new DateOnly(2028, 2, 29),
                ],
                result);
        }

        [Fact]
        public void Upcoming_WithEveryTwoYears_AdvancesIntervalYears()
        {
            // Arrange
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Yearly,
                new DateOnly(2026, 11, 16),
                Interval: 2);

            // Act
            var result = RecurrenceCalendar.Upcoming(pattern, new DateOnly(2026, 12, 1), 2);

            // Assert
            Assert.Equal([new DateOnly(2028, 11, 16), new DateOnly(2030, 11, 16)], result);
        }

        [Fact]
        public void Upcoming_WithEndDate_StopsOnTheEndDate()
        {
            // Arrange
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Monthly,
                new DateOnly(2026, 12, 16),
                DaysOfMonth: [16],
                EndDate: new DateOnly(2027, 1, 16));

            // Act
            var result = RecurrenceCalendar.Upcoming(pattern, new DateOnly(2026, 12, 1), 3);

            // Assert
            Assert.Equal([new DateOnly(2026, 12, 16), new DateOnly(2027, 1, 16)], result);
        }

        [Fact]
        public void Upcoming_WithOccurrenceCount_CountsFromTheFirstDueDate()
        {
            // Arrange: 3 cuotas, la primera ya pasó
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Monthly,
                new DateOnly(2026, 11, 10),
                DaysOfMonth: [10],
                OccurrenceCount: 3);

            // Act
            var result = RecurrenceCalendar.Upcoming(pattern, new DateOnly(2026, 12, 1), 3);

            // Assert
            Assert.Equal([new DateOnly(2026, 12, 10), new DateOnly(2027, 1, 10)], result);
        }

        [Fact]
        public void NextDueDate_WhenAllOccurrencesEnded_ReturnsNull()
        {
            // Arrange
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Daily,
                new DateOnly(2026, 11, 1),
                OccurrenceCount: 2);

            // Act
            var result = RecurrenceCalendar.NextDueDate(pattern, new DateOnly(2026, 12, 1));

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public void Upcoming_NearTheMaximumDate_StopsWithoutOverflow()
        {
            // Arrange
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Yearly,
                new DateOnly(9998, 6, 1));

            // Act
            var result = RecurrenceCalendar.Upcoming(pattern, new DateOnly(9998, 1, 1), 3);

            // Assert
            Assert.Equal([new DateOnly(9998, 6, 1), new DateOnly(9999, 6, 1)], result);
        }

        [Theory]
        [InlineData(RecurrenceFrequency.Weekly, "2026-12-09", true)] // miércoles elegido
        [InlineData(RecurrenceFrequency.Weekly, "2026-12-10", false)] // jueves no elegido
        public void IncludesFirstDueDate_WithWeekly_ChecksTheWeekDay(
            RecurrenceFrequency frequency,
            string firstDueDate,
            bool expected)
        {
            // Arrange
            var pattern = new RecurrencePattern(
                frequency,
                DateOnly.Parse(firstDueDate),
                DaysOfWeek: [DayOfWeek.Monday, DayOfWeek.Wednesday]);

            // Act
            var result = RecurrenceCalendar.IncludesFirstDueDate(pattern);

            // Assert
            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData("2026-12-15", true)]
        [InlineData("2026-12-14", false)]
        [InlineData("2027-02-28", true)] // el 31 se ajusta al 28 de febrero
        [InlineData("2027-04-30", true)] // el 31 se ajusta al 30 de abril
        [InlineData("2027-03-30", false)] // marzo tiene 31
        public void IncludesFirstDueDate_WithMonthly_ConsidersMonthEndAdjustment(
            string firstDueDate,
            bool expected)
        {
            // Arrange
            var pattern = new RecurrencePattern(
                RecurrenceFrequency.Monthly,
                DateOnly.Parse(firstDueDate),
                DaysOfMonth: [15, 31]);

            // Act
            var result = RecurrenceCalendar.IncludesFirstDueDate(pattern);

            // Assert
            Assert.Equal(expected, result);
        }
    }
}
