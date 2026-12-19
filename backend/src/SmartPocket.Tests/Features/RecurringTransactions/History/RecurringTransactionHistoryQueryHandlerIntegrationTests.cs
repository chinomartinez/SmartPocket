using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.RecurringTransactions.History;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.RecurringTransactions.History
{
    [IntegrationTest]
    public class RecurringTransactionHistoryQueryHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        // Hoy: sábado 2026-11-21 en Buenos Aires
        private static readonly DateTimeOffset Now = new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);
        private static readonly DateOnly Today = new(2026, 11, 21);

        private readonly IntegrationTestFixture _fixture;
        private readonly RecurringTransactionHistoryQueryHandler _handler;

        public RecurringTransactionHistoryQueryHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
            _handler = new RecurringTransactionHistoryQueryHandler(
                fixture.SmartPocketContext,
                new RecurringTransactionHistoryQueryValidator(fixture.SmartPocketContext),
                TestUserClock.At(Now));
        }

        [Fact]
        public async Task GetHistory_WithResolvedPendingAndInAdvance_ReturnsOnlyTheResolvedBeforeTodayInThePeriodNewestFirst()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await RecurringTestData.AddAccount(_fixture, "Cuenta historial", cancellationToken);
            var otherAccount = await RecurringTestData.AddAccount(_fixture, "Otra cuenta historial", cancellationToken);
            var category = await RecurringTestData.AddCategory(_fixture, "Servicios historial", cancellationToken);

            // Días 1 y 16 desde el 10/08, con confirmación automática: todo lo vencido se guardó tarde
            var rule = new RecurringTransaction(account.Id, category.Id, "Internet", 25000,
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 8, 10), DaysOfMonth: [1, 16]),
                new DateOnly(2026, 8, 10),
                autoConfirm: true);

            await OccurrenceTestData.AddRulesWithDueOccurrences(_fixture, Today, cancellationToken, rule);

            // 16/08 pagado (fuera del período); 01/09 omitido; 16/09 pagado desde otra cuenta y con otro
            // monto; 01/10 queda Vencida; 16/10 omitido; el 01/12 se paga por adelantado
            await ConfirmPaid(rule, new DateOnly(2026, 8, 16), 25000, account, cancellationToken);
            await OccurrenceTestData.Skip(_fixture, rule, new DateOnly(2026, 9, 1), cancellationToken, Now);
            await ConfirmPaid(rule, new DateOnly(2026, 9, 16), 26500, otherAccount, cancellationToken);
            await OccurrenceTestData.Skip(_fixture, rule, new DateOnly(2026, 10, 16), cancellationToken, Now);
            await ConfirmPaid(rule, new DateOnly(2026, 12, 1), 25000, account, cancellationToken);

            var query = new RecurringTransactionHistoryQuery
            {
                RecurringTransactionId = rule.Id,
                From = new DateOnly(2026, 9, 1),
                To = new DateOnly(2026, 12, 31),
            };

            // Act
            var result = await _handler.GetHistory(query, cancellationToken);

            // Assert: solo lo resuelto con fecha anterior a hoy, del más nuevo al más viejo
            Assert.True(result.IsSuccess);
            Assert.Equal(
                [
                    (new DateOnly(2026, 10, 16), OccurrenceStatus.Skipped),
                    (new DateOnly(2026, 9, 16), OccurrenceStatus.Confirmed),
                    (new DateOnly(2026, 9, 1), OccurrenceStatus.Skipped),
                ],
                result.Value.Select(x => (x.DueDate, x.Status)));

            // La Confirmada, con lo que se pagó y quién la confirmó
            var paid = result.Value[1];
            Assert.Equal(26500, paid.Amount);
            Assert.Equal("Otra cuenta historial", paid.Account.Name);
            Assert.Equal(OccurrenceConfirmedBy.Manual, paid.ConfirmedBy);
            Assert.Equal(new DateOnly(2026, 9, 16), paid.PaymentDate);

            // La Omitida, con el monto planificado de su copia y sin la marca: ya la resolvió el usuario
            var skipped = result.Value[0];
            Assert.Equal(25000, skipped.Amount);
            Assert.Null(skipped.ConfirmedBy);
            Assert.False(skipped.AutoConfirmFailed);
            Assert.False(skipped.DisappearsOnUndo);
        }

        [Fact]
        public async Task GetHistory_WithAutomaticConfirmation_ReturnsConfirmedByAutomatic()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: se confirmó sola el 20/11 (ayer)
            var account = await RecurringTestData.AddAccount(_fixture, "Cuenta historial automática", cancellationToken);
            var category = await RecurringTestData.AddCategory(_fixture, "Servicios historial automática", cancellationToken);

            var yesterday = Today.AddDays(-1);
            var rule = new RecurringTransaction(account.Id, category.Id, "Spotify", 4000,
                new RecurrencePattern(RecurrenceFrequency.Monthly, yesterday, DaysOfMonth: [20]),
                yesterday,
                autoConfirm: true);

            await OccurrenceTestData.AddRulesWithDueOccurrences(_fixture, yesterday, cancellationToken, rule);

            var query = new RecurringTransactionHistoryQuery
            {
                RecurringTransactionId = rule.Id,
                From = new DateOnly(2026, 11, 1),
                To = new DateOnly(2026, 11, 30),
            };

            // Act
            var result = await _handler.GetHistory(query, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);
            var occurrence = Assert.Single(result.Value);
            Assert.Equal(OccurrenceStatus.Confirmed, occurrence.Status);
            Assert.Equal(OccurrenceConfirmedBy.Automatic, occurrence.ConfirmedBy);
            Assert.Equal(4000, occurrence.Amount);
        }

        [Theory]
        [InlineData("regla inexistente", nameof(RecurringTransactionHistoryQuery.RecurringTransactionId))]
        [InlineData("desde posterior a hasta", nameof(RecurringTransactionHistoryQuery.To))]
        [InlineData("sin desde", nameof(RecurringTransactionHistoryQuery.From))]
        [InlineData("sin hasta", nameof(RecurringTransactionHistoryQuery.To))]
        public async Task GetHistory_WithInvalidQuery_ReturnsError(string scenario, string expectedProperty)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await RecurringTestData.AddAccount(_fixture, $"Cuenta historial {scenario}", cancellationToken);
            var category = await RecurringTestData.AddCategory(_fixture, $"Servicios historial {scenario}", cancellationToken);

            var rule = new RecurringTransaction(account.Id, category.Id, "Internet", 25000,
                new RecurrencePattern(RecurrenceFrequency.Monthly, Today, DaysOfMonth: [16]), Today);

            await OccurrenceTestData.AddRulesWithDueOccurrences(_fixture, Today, cancellationToken, rule);

            var query = new RecurringTransactionHistoryQuery
            {
                RecurringTransactionId = rule.Id,
                From = new DateOnly(2026, 11, 1),
                To = new DateOnly(2026, 11, 30),
            };

            switch (scenario)
            {
                case "regla inexistente": query.RecurringTransactionId = 999_999; break;
                case "desde posterior a hasta": query.From = new DateOnly(2026, 12, 1); break;
                case "sin desde": query.From = default; break;
                case "sin hasta": query.To = default; break;
                default: throw new ArgumentOutOfRangeException(nameof(scenario));
            }

            // Act
            var result = await _handler.GetHistory(query, cancellationToken);

            // Assert
            Assert.False(result.IsSuccess);
            var error = Assert.Single(result.Error);
            Assert.Equal(expectedProperty, error.PropertyName);
        }

        // Pago de una fecha pasada hecho ese día; uno por adelantado, hoy.
        private Task<int> ConfirmPaid(
            RecurringTransaction rule,
            DateOnly dueDate,
            decimal amount,
            Account account,
            CancellationToken cancellationToken)
        {
            return OccurrenceTestData.Confirm(
                _fixture, rule, dueDate, cancellationToken,
                amount: amount,
                paymentDate: dueDate < Today ? dueDate : Today,
                accountId: account.Id,
                now: Now);
        }
    }
}
