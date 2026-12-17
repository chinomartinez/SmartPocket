using SmartPocket.Domain;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.ConfirmOccurrence;
using SmartPocket.Features.RecurringTransactions.Detail;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.RecurringTransactions.SkipOccurrence;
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
        public async Task Get_WithOverdueAndResolvedInAdvance_ReturnsTheRuleItsOverdueAndItsNextOccurrences()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await AddAccount("Cuenta detalle", cancellationToken);
            var category = await AddCategory("Servicios detalle", cancellationToken);

            // Mensual día 16 desde el 10/08: vencieron el 16/08, 16/09, 16/10 y 16/11
            var rule = new RecurringTransaction(account.Id, category.Id, "Internet", 25000,
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 8, 10), DaysOfMonth: [16]),
                new DateOnly(2026, 8, 10));

            await AddRules(cancellationToken, rule);
            await StoreDueOccurrences(cancellationToken, rule);

            // El 16/09 se pagó; el 16/12 se omitió por adelantado; el 16/06/2027 se pagó por adelantado
            await Confirm(rule, new DateOnly(2026, 9, 16), 26000, account, category, cancellationToken);
            await Skip(rule, new DateOnly(2026, 12, 16), cancellationToken);
            await Confirm(rule, new DateOnly(2027, 6, 16), 27000, account, category, cancellationToken);

            // Act
            var result = await _handler.Get(rule.Id, cancellationToken);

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
            Assert.Equal(new DateOnly(2026, 8, 16), result.NextOccurrenceDate);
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
        public async Task Get_WithOnceRulePaidInAdvance_ReturnsItFinishedWithTheAutoConfirmSeal()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: pago único del 20/12, con confirmación automática, pagado por adelantado
            var account = await AddAccount("Cuenta único", cancellationToken);
            var category = await AddCategory("Impuestos detalle", cancellationToken);

            var rule = new RecurringTransaction(account.Id, category.Id, "Patente", 50000,
                new RecurrencePattern(RecurrenceFrequency.Once, new DateOnly(2026, 12, 20)),
                Today,
                autoConfirm: true);

            await AddRules(cancellationToken, rule);
            await Confirm(rule, new DateOnly(2026, 12, 20), 50000, account, category, cancellationToken);

            // Act
            var result = await _handler.Get(rule.Id, cancellationToken);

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
        public async Task Get_WithMissingRule_ReturnsNull()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Act
            var result = await _handler.Get(999_999, cancellationToken);

            // Assert
            Assert.Null(result);
        }

        private async Task Confirm(
            RecurringTransaction rule,
            DateOnly dueDate,
            decimal amount,
            Account account,
            Category category,
            CancellationToken cancellationToken)
        {
            var userClock = TestUserClock.At(Now);
            var confirmHandler = new OccurrenceConfirmCommandHandler(
                _fixture.SmartPocketContext,
                new OccurrenceConfirmCommandValidator(_fixture.SmartPocketContext, userClock),
                userClock);

            var errors = await confirmHandler.Confirm(new OccurrenceConfirmCommand
            {
                RecurringTransactionId = rule.Id,
                DueDate = dueDate,
                Amount = amount,
                PaymentDate = dueDate < Today ? dueDate : Today,
                AccountId = account.Id,
                CategoryId = category.Id,
                Description = rule.Description,
            }, cancellationToken);

            Assert.True(errors.IsEmpty);
        }

        private async Task Skip(RecurringTransaction rule, DateOnly dueDate, CancellationToken cancellationToken)
        {
            var skipHandler = new OccurrenceSkipCommandHandler(
                _fixture.SmartPocketContext,
                new OccurrenceSkipCommandValidator(_fixture.SmartPocketContext),
                TestUserClock.At(Now));

            var errors = await skipHandler.Skip(
                new OccurrenceSkipCommand { RecurringTransactionId = rule.Id, DueDate = dueDate },
                cancellationToken);

            Assert.True(errors.IsEmpty);
        }

        private async Task<Account> AddAccount(string name, CancellationToken cancellationToken)
        {
            var account = new Account(
                name: name,
                icon: new Icon("wallet", "#FFFFFF"),
                currencyCode: "ARS",
                initialBalance: 0,
                includeInBalanceGlobal: true,
                isPrincipal: false);

            _fixture.SmartPocketContext.AddEntity(account);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            return account;
        }

        private async Task<Category> AddCategory(string name, CancellationToken cancellationToken)
        {
            var category = new Category(name, new Icon("home", "#FFFFFF"), isIncome: false);

            _fixture.SmartPocketContext.AddEntity(category);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            return category;
        }

        private async Task StoreDueOccurrences(CancellationToken cancellationToken, params RecurringTransaction[] rules)
        {
            var processor = new DueOccurrenceProcessor(_fixture.SmartPocketContext);

            foreach (var rule in rules)
                await processor.AddDueOccurrences(rule, Today, cancellationToken);

            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);
        }

        private async Task AddRules(CancellationToken cancellationToken, params RecurringTransaction[] rules)
        {
            foreach (var rule in rules)
                _fixture.SmartPocketContext.AddEntity(rule);

            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);
        }
    }
}
