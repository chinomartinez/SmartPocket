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
        public void NextMonthlyDueDate_WithFixedDates_ReturnsExpectedDate(
            string firstDueDate,
            string today,
            int dayOfMonth,
            string expected)
        {
            // Arrange
            var firstDue = DateOnly.Parse(firstDueDate);
            var currentDate = DateOnly.Parse(today);
            var expectedDate = DateOnly.Parse(expected);

            // Act
            var result = RecurrenceCalendar.NextMonthlyDueDate(firstDue, dayOfMonth, currentDate);

            // Assert
            Assert.Equal(expectedDate, result);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(32)]
        public void NextMonthlyDueDate_WithInvalidDayOfMonth_Throws(int dayOfMonth)
        {
            // Arrange
            var firstDue = new DateOnly(2026, 1, 15);
            var today = new DateOnly(2026, 1, 15);

            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => RecurrenceCalendar.NextMonthlyDueDate(firstDue, dayOfMonth, today));

            // Assert
            Assert.Equal("dayOfMonth", exception.ParamName);
        }
    }
}
