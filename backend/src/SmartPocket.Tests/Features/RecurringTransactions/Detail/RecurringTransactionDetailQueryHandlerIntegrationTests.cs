using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.RecurringTransactions.Detail;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.RecurringTransactions.Detail
{
    [IntegrationTest]
    public class RecurringTransactionDetailQueryHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        // Hoy: sábado 2026-11-21 en Buenos Aires
        private static readonly DateTimeOffset Now = new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);
        private static readonly DateOnly Today = new(2026, 11, 21);

        private readonly IntegrationTestFixture _fixture;
        private readonly RecurringTransactionDetailQueryHandler _handler;

        public RecurringTransactionDetailQueryHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
            _handler = new RecurringTransactionDetailQueryHandler(fixture.SmartPocketContext, TestUserClock.At(Now));
        }

        [Fact]
        public async Task TryGet_WithOverdueAndResolvedInAdvance_ReturnsTheRuleItsOverdueAndItsNextOccurrences()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await RecurringTestData.AddAccount(_fixture, "Cuenta detalle", cancellationToken);
            var category = await RecurringTestData.AddCategory(_fixture, "Servicios detalle", cancellationToken);

            // Mensual día 16 desde el 10/08: vencieron el 16/08, 16/09, 16/10 y 16/11
            var rule = new RecurringTransaction(account.Id, category.Id, "Internet", 25000,
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 8, 10), DaysOfMonth: [16]),
                new DateOnly(2026, 8, 10));

            await OccurrenceTestData.AddRulesWithDueOccurrences(_fixture, Today, cancellationToken, rule);

            // El 16/09 se pagó; el 16/12 se omitió por adelantado; el 16/06/2027 se pagó por adelantado
            await ConfirmPaid(rule, new DateOnly(2026, 9, 16), 26000, account, cancellationToken);
            await OccurrenceTestData.Skip(_fixture, rule, new DateOnly(2026, 12, 16), cancellationToken, Now);
            await ConfirmPaid(rule, new DateOnly(2027, 6, 16), 27000, account, cancellationToken);

            // Act
            var result = await _handler.TryGet(rule.Id, cancellationToken);

            // Assert: los datos de la regla
            Assert.NotNull(result);
            Assert.Equal("Internet", result.Description);
            Assert.Equal(25000, result.PlannedAmount);
            Assert.Equal(RecurrenceFrequency.Monthly, result.Frequency);
            Assert.Equal([16], result.DaysOfMonth);
            Assert.Equal(new DateOnly(2026, 8, 10), result.StartDate);
            Assert.Null(result.EndDate);
            Assert.False(result.AutoConfirm);
            Assert.Equal(RecurringTransactionStatus.Active, result.Status);
            // La próxima no es la Vencida más antigua: el 16/12 se omitió, queda el 16/01
            Assert.Equal(new DateOnly(2027, 1, 16), result.NextOccurrenceDate);
            Assert.Equal(3, result.OverdueCount);
            Assert.Equal("Cuenta detalle", result.Account.Name);
            Assert.Equal("Servicios detalle", result.Category.Name);

            // Las Vencidas: las Pendientes anteriores a hoy, sin la que se pagó
            Assert.Equal(
                [new DateOnly(2026, 8, 16), new DateOnly(2026, 10, 16), new DateOnly(2026, 11, 16)],
                result.Overdue.Select(x => x.DueDate));
            Assert.All(result.Overdue, x => Assert.Equal(OccurrenceStatus.Pending, x.Status));
            Assert.All(result.Overdue, x => Assert.Equal(rule.Id, x.RecurringTransactionId));

            // Las próximas fechas: las primeras 5 desde hoy, con la omitida en su lugar, más el pago
            // por adelantado que queda más lejos
            Assert.Equal(
                [
                    (new DateOnly(2026, 12, 16), OccurrenceStatus.Skipped),
                    (new DateOnly(2027, 1, 16), OccurrenceStatus.Scheduled),
                    (new DateOnly(2027, 2, 16), OccurrenceStatus.Scheduled),
                    (new DateOnly(2027, 3, 16), OccurrenceStatus.Scheduled),
                    (new DateOnly(2027, 4, 16), OccurrenceStatus.Scheduled),
                    (new DateOnly(2027, 6, 16), OccurrenceStatus.Confirmed),
                ],
                result.NextOccurrences.Select(x => (x.DueDate, x.Status)));

            var paidInAdvance = result.NextOccurrences[^1];
            Assert.Equal(27000, paidInAdvance.Amount);
            Assert.Equal(OccurrenceConfirmedBy.Manual, paidInAdvance.ConfirmedBy);
            Assert.Equal(Today, paidInAdvance.PaymentDate);

            // Los pagos registrados: el del 16/09 y el del 16/06/2027
            Assert.Equal(2, result.RegisteredPaymentCount);
        }

        [Fact]
        public async Task TryGet_WithOnceRulePaidInAdvance_ReturnsItFinishedWithTheAutoConfirmSeal()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: pago único del 20/12, con confirmación automática, pagado por adelantado
            var account = await RecurringTestData.AddAccount(_fixture, "Cuenta único", cancellationToken);
            var category = await RecurringTestData.AddCategory(_fixture, "Impuestos detalle", cancellationToken);

            var rule = new RecurringTransaction(account.Id, category.Id, "Patente", 50000,
                new RecurrencePattern(RecurrenceFrequency.Once, new DateOnly(2026, 12, 20)),
                Today,
                autoConfirm: true);

            await OccurrenceTestData.AddRulesWithDueOccurrences(_fixture, Today, cancellationToken, rule);
            await ConfirmPaid(rule, new DateOnly(2026, 12, 20), 50000, account, cancellationToken);

            // Act
            var result = await _handler.TryGet(rule.Id, cancellationToken);

            // Assert: ya no le queda nada por resolver, aunque el pago tenga fecha futura (C7)
            Assert.NotNull(result);
            Assert.True(result.AutoConfirm);
            Assert.Equal(RecurringTransactionStatus.Finished, result.Status);
            Assert.Null(result.NextOccurrenceDate);
            Assert.Empty(result.Overdue);

            var occurrence = Assert.Single(result.NextOccurrences);
            Assert.Equal((new DateOnly(2026, 12, 20), OccurrenceStatus.Confirmed), (occurrence.DueDate, occurrence.Status));
            Assert.Equal(1, result.RegisteredPaymentCount);
        }

        [Fact]
        public async Task TryGet_WithMissingRule_ReturnsNull()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Act
            var result = await _handler.TryGet(999_999, cancellationToken);

            // Assert
            Assert.Null(result);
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
