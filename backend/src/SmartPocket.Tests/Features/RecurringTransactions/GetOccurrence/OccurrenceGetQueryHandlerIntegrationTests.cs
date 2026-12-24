using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.RecurringTransactions.GetOccurrence;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.RecurringTransactions.GetOccurrence
{
    [IntegrationTest]
    public class OccurrenceGetQueryHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        // Mensual, día 5, desde el 01/11/2026. Hoy es RecurringTestData.Today.
        private static readonly RecurrencePattern Monthly =
            new(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]);

        private readonly IntegrationTestFixture _fixture;
        private readonly OccurrenceGetQueryHandler _handler;

        public OccurrenceGetQueryHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
            _handler = new OccurrenceGetQueryHandler(
                fixture.SmartPocketContext,
                TestUserClock.At(RecurringTestData.Now));
        }

        [Theory]
        [InlineData("2026-11-05")] // Anterior a hoy: está en el historial
        [InlineData("2027-01-05")] // Pagada por adelantado: está en las próximas fechas
        public async Task TryGet_WithConfirmedOccurrence_ReturnsWhatWasPaid(string date)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var dueDate = DateOnly.Parse(date);
            var rule = await OccurrenceTestData.AddRule(_fixture, $"Netflix {date}", Monthly, cancellationToken);
            await OccurrenceTestData.Confirm(_fixture, rule, dueDate, cancellationToken, amount: 9000);

            // Act
            var result = await _handler.TryGet(rule.Id, dueDate, cancellationToken);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(rule.Id, result.RecurringTransactionId);
            Assert.Equal(dueDate, result.DueDate);
            Assert.Equal(OccurrenceStatus.Confirmed, result.Status);
            Assert.Equal(9000, result.Amount);
            Assert.Equal(RecurringTestData.Today, result.PaymentDate);
            Assert.Equal(rule.AccountId, result.Account.Id);
            Assert.Equal(rule.CategoryId, result.Category.Id);
            Assert.False(result.DisappearsOnUndo);
        }

        [Fact]
        public async Task TryGet_WithoutStoredOccurrenceOnThatDate_ReturnsNull()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: el 05/01/2027 es una Programada, que no se guarda
            var rule = await OccurrenceTestData.AddRule(_fixture, "Netflix programada", Monthly, cancellationToken);

            // Act
            var result = await _handler.TryGet(rule.Id, new DateOnly(2027, 1, 5), cancellationToken);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task TryGet_WhenTheRuleWasDeleted_ReturnsNull()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var dueDate = new DateOnly(2026, 11, 5);
            var rule = await OccurrenceTestData.AddRule(_fixture, "Netflix eliminada", Monthly, cancellationToken);
            await OccurrenceTestData.Confirm(_fixture, rule, dueDate, cancellationToken);
            await OccurrenceTestData.DeleteRule(_fixture, rule, cancellationToken);

            // Act
            var result = await _handler.TryGet(rule.Id, dueDate, cancellationToken);

            // Assert
            Assert.Null(result);
        }
    }
}
