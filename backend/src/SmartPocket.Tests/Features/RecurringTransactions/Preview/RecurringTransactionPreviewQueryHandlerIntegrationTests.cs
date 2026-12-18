using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.RecurringTransactions.Preview;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.RecurringTransactions.Preview
{
    [IntegrationTest]
    public class RecurringTransactionPreviewQueryHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private readonly IntegrationTestFixture _fixture;
        private readonly RecurringTransactionPreviewQueryHandler _handler;

        public RecurringTransactionPreviewQueryHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;

            var context = fixture.SmartPocketContext;
            _handler = new RecurringTransactionPreviewQueryHandler(
                context,
                new RecurringTransactionPreviewRequestValidator(context),
                TestUserClock.At(RecurringTestData.Now));
        }

        [Fact]
        public async Task Preview_WhenEditingWithStoredOutOfTheNewCalendar_ShowsWhereTheRuleEnds()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: día 10, 12 veces desde el 09/09, guardadas del 10/09 al 10/12 (hoy); se cambia al día 15
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Cuotas preview",
                new RecurrencePattern(
                    RecurrenceFrequency.Monthly,
                    new DateOnly(2026, 9, 9),
                    DaysOfMonth: [10],
                    OccurrenceCount: 12),
                cancellationToken);

            var request = new RecurringTransactionPreviewRequest
            {
                RecurringTransactionId = rule.Id,
                Frequency = RecurrenceFrequency.Monthly,
                DaysOfMonth = [15],
                StartDate = new DateOnly(2026, 9, 9),
                OccurrenceCount = 12,
            };

            // Act
            var result = await _handler.Preview(request, cancellationToken);

            // Assert: las 4 guardadas cuentan; quedan 8, del 15/12 al 15/07/2027
            Assert.True(result.IsSuccess);
            Assert.Equal(
                [new DateOnly(2026, 12, 15), new DateOnly(2027, 1, 15), new DateOnly(2027, 2, 15)],
                result.Value.DueDates);
            Assert.Equal(new DateOnly(2027, 7, 15), result.Value.LastDueDate);
            Assert.Equal(8, result.Value.RemainingCount);
        }

        [Fact]
        public async Task Preview_WhenEditingWithAnEndThatLeavesEverythingInThePast_HasNothingLeft()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 5 desde el 01/11, con el 05/11 y el 05/12 guardados; termina hoy
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Termina hoy preview",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]),
                cancellationToken);

            var request = new RecurringTransactionPreviewRequest
            {
                RecurringTransactionId = rule.Id,
                Frequency = RecurrenceFrequency.Monthly,
                DaysOfMonth = [5],
                StartDate = new DateOnly(2026, 11, 1),
                EndDate = RecurringTestData.Today,
            };

            // Act
            var result = await _handler.Preview(request, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Empty(result.Value.DueDates);
            Assert.Equal(new DateOnly(2026, 12, 5), result.Value.LastDueDate);
            Assert.Equal(0, result.Value.RemainingCount);
        }

        [Fact]
        public async Task Preview_WhenEditingWithAPaymentInAdvanceAfterTheNewEnd_EndsOnTheLastDueDateWithinTheEnd()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 20 desde el 20/06; hoy (10/12) se paga por adelantado el 20/01 y se
            // pone "Termina el 31/12"
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Alquiler adelantado",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 6, 20), DaysOfMonth: [20]),
                cancellationToken);

            await OccurrenceTestData.Confirm(_fixture, rule, new DateOnly(2027, 1, 20), cancellationToken);

            var request = new RecurringTransactionPreviewRequest
            {
                RecurringTransactionId = rule.Id,
                Frequency = RecurrenceFrequency.Monthly,
                DaysOfMonth = [20],
                StartDate = new DateOnly(2026, 6, 20),
                EndDate = new DateOnly(2026, 12, 31),
            };

            // Act
            var result = await _handler.Preview(request, cancellationToken);

            // Assert: termina el 20/12; el pago del 20/01 queda guardado, pero está después del fin (H28)
            Assert.True(result.IsSuccess);
            Assert.Equal([new DateOnly(2026, 12, 20)], result.Value.DueDates);
            Assert.Equal(new DateOnly(2026, 12, 20), result.Value.LastDueDate);
            Assert.Equal(1, result.Value.RemainingCount);
        }

        [Fact]
        public async Task Preview_WithAnUnknownRule_ReturnsTheError()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var request = new RecurringTransactionPreviewRequest
            {
                RecurringTransactionId = 999999,
                Frequency = RecurrenceFrequency.Once,
                StartDate = RecurringTestData.Today,
            };

            // Act
            var result = await _handler.Preview(request, cancellationToken);

            // Assert
            var error = Assert.Single(result.Error);
            Assert.Equal(nameof(RecurringTransactionPreviewRequest.RecurringTransactionId), error.PropertyName);
        }
    }
}
