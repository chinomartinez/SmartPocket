using SmartPocket.Domain;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Dashboard.UpcomingRules;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.Dashboard.UpcomingRules
{
    [IntegrationTest]
    public class UpcomingRulesQueryHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        // Hoy: sábado 2026-11-21 en Buenos Aires
        private static readonly DateTimeOffset Now = new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);
        private static readonly DateOnly Today = new(2026, 11, 21);

        // Mensual día 16 desde el 10/08: hoy tiene cuatro Vencidas y la próxima es el 16/12
        private static readonly RecurrencePattern MonthlyOn16 =
            new(RecurrenceFrequency.Monthly, new DateOnly(2026, 8, 10), DaysOfMonth: [16]);

        // Pago único del 10/11: hoy solo tiene una Vencida
        private static readonly RecurrencePattern OnceOn10November =
            new(RecurrenceFrequency.Once, new DateOnly(2026, 11, 10));

        private readonly IntegrationTestFixture _fixture;
        private readonly UpcomingRulesQueryHandler _handler;

        public UpcomingRulesQueryHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
            _handler = new UpcomingRulesQueryHandler(fixture.SmartPocketContext, TestUserClock.At(Now));
        }

        [Fact]
        public async Task Get_WithSeveralRules_ReturnsEachRuleWithItsNextOccurrenceOrderedByDate()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await AddAccount("Cuenta dashboard", cancellationToken);
            var services = await AddCategory("Servicios", isIncome: false, cancellationToken);

            await AddRules(cancellationToken,
                // Mensual día 16: el 16/11 ya pasó, la próxima es el 16/12
                new RecurringTransaction(account.Id, services.Id, "Internet", 25000,
                    new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 8, 10), DaysOfMonth: [16]), Today),
                // Todos los lunes: la próxima es el lunes 23/11
                new RecurringTransaction(account.Id, services.Id, "Clases", 10000,
                    new RecurrencePattern(RecurrenceFrequency.Weekly, new DateOnly(2026, 11, 2), DaysOfWeek: [DayOfWeek.Monday]), Today),
                // Vence hoy
                new RecurringTransaction(account.Id, services.Id, "Café", 3000,
                    new RecurrencePattern(RecurrenceFrequency.Once, Today), Today),
                // Ya pasó y no se guardó nada: Finalizada, no aparece
                new RecurringTransaction(account.Id, services.Id, "Patente", 50000,
                    new RecurrencePattern(RecurrenceFrequency.Once, new DateOnly(2026, 11, 10)), Today));

            // Act
            var result = await _handler.Get(account.Id, cancellationToken);

            // Assert
            Assert.Equal(
                [
                    ("Café", Today, OccurrenceStatus.Scheduled),
                    ("Clases", new DateOnly(2026, 11, 23), OccurrenceStatus.Scheduled),
                    ("Internet", new DateOnly(2026, 12, 16), OccurrenceStatus.Scheduled),
                ],
                result.Select(x => (x.Description, x.NextOccurrence!.DueDate, x.NextOccurrence.Status)));

            var internet = result[^1];
            Assert.True(internet.RecurringTransactionId > 0);
            Assert.Equal(25000, internet.PlannedAmount);
            Assert.False(internet.IsIncome);
            Assert.Equal("ARS", internet.Currency.Code);
            Assert.Equal("Cuenta dashboard", internet.Account.Name);
            Assert.Equal("home", internet.Category.Icon.Code);
            Assert.Equal(0, internet.OverdueCount);

            var next = internet.NextOccurrence!;
            Assert.Equal(internet.RecurringTransactionId, next.RecurringTransactionId);
            Assert.Equal(25000, next.Amount);
            Assert.Equal("Cuenta dashboard", next.Account.Name);
            Assert.Equal("Servicios", next.Category.Name);
        }

        [Fact]
        public async Task Get_WithRulesOfAnotherAccount_ReturnsOnlyTheRulesOfTheGivenAccount()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await AddAccount("Cuenta elegida", cancellationToken);
            var otherAccount = await AddAccount("Otra cuenta", cancellationToken);
            var services = await AddCategory("Servicios", isIncome: false, cancellationToken);

            var tomorrow = new RecurrencePattern(RecurrenceFrequency.Once, Today.AddDays(1));

            await AddRules(cancellationToken,
                new RecurringTransaction(account.Id, services.Id, "Mía", 1000, tomorrow, Today),
                new RecurringTransaction(otherAccount.Id, services.Id, "Otra", 1000, tomorrow, Today));

            // Act
            var result = await _handler.Get(account.Id, cancellationToken);

            // Assert
            var rule = Assert.Single(result);
            Assert.Equal("Mía", rule.Description);
        }

        [Fact]
        public async Task Get_WithOverdue_ReturnsTodaysPendingOrTheNextScheduledWithTheOverdueCount()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await AddAccount("Cuenta vencidas", cancellationToken);
            var services = await AddCategory("Servicios", isIncome: false, cancellationToken);

            // Mensual día 16, genera desde el 10/08: el 16/08, 16/09, 16/10 y 16/11 vencieron sin resolver
            var internet = new RecurringTransaction(account.Id, services.Id, "Internet", 25000,
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 8, 10), DaysOfMonth: [16]),
                new DateOnly(2026, 8, 10));
            // Diaria desde ayer: ayer venció sin resolver y hoy está Pendiente
            var cafe = new RecurringTransaction(account.Id, services.Id, "Café", 3000,
                new RecurrencePattern(RecurrenceFrequency.Daily, Today.AddDays(-1)),
                Today.AddDays(-1));

            await AddRules(cancellationToken, internet, cafe);
            await StoreDueOccurrences(cancellationToken, internet, cafe);

            // Act
            var result = await _handler.Get(account.Id, cancellationToken);

            // Assert: la fila no es la Vencida más antigua, sino lo de hoy o lo próximo
            Assert.Equal(
                [
                    ("Café", Today, OccurrenceStatus.Pending, 1),
                    ("Internet", new DateOnly(2026, 12, 16), OccurrenceStatus.Scheduled, 4),
                ],
                result.Select(x => (x.Description, x.NextOccurrence!.DueDate, x.NextOccurrence.Status, x.OverdueCount)));
        }

        [Fact]
        public async Task Get_WithTheOldAccountOfARuleWithNextOccurrence_DoesNotReturnIt()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var (oldAccount, _) = await AddRuleThatChangedAccountAfterItsOverdue("Internet", MonthlyOn16, cancellationToken);

            // Act
            var result = await _handler.Get(oldAccount.Id, cancellationToken);

            // Assert: la próxima, el 16/12, es Programada y usa la cuenta nueva de la regla: acá no aparece
            Assert.Empty(result);
        }

        [Fact]
        public async Task Get_WithTheNewAccountOfARuleWithNextOccurrence_ReturnsItWithTheOverdueCount()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var (_, newAccount) = await AddRuleThatChangedAccountAfterItsOverdue("Cable", MonthlyOn16, cancellationToken);

            // Act
            var result = await _handler.Get(newAccount.Id, cancellationToken);

            // Assert
            var rule = Assert.Single(result);
            Assert.Equal(
                (new DateOnly(2026, 12, 16), newAccount.Id, 4),
                (rule.NextOccurrence!.DueDate, rule.NextOccurrence.Account.Id, rule.OverdueCount));
        }

        [Fact]
        public async Task Get_WithTheOldAccountOfARuleWithOnlyOverdue_DoesNotReturnIt()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var (oldAccount, _) = await AddRuleThatChangedAccountAfterItsOverdue("Patente", OnceOn10November, cancellationToken);

            // Act
            var result = await _handler.Get(oldAccount.Id, cancellationToken);

            // Assert: sin ocurrencia, la fila usa la cuenta de la regla, no la de su Vencida
            Assert.Empty(result);
        }

        [Fact]
        public async Task Get_WithTheNewAccountOfARuleWithOnlyOverdue_ReturnsItWithoutNextOccurrence()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var (_, newAccount) = await AddRuleThatChangedAccountAfterItsOverdue("Multa", OnceOn10November, cancellationToken);

            // Act
            var result = await _handler.Get(newAccount.Id, cancellationToken);

            // Assert
            var rule = Assert.Single(result);
            Assert.Equal(
                ("Multa", newAccount.Id, (DateOnly?)null, 1),
                (rule.Description, rule.Account.Id, rule.NextOccurrence?.DueDate, rule.OverdueCount));
        }

        [Fact]
        public async Task Get_WithAnActiveRuleWithOnlyOverdue_ReturnsItLastWithoutNextOccurrence()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await AddAccount("Cuenta patente", cancellationToken);
            var services = await AddCategory("Servicios", isIncome: false, cancellationToken);

            // Pago único del 10/11, sin pagar: sigue Activa, pero no tiene nada de hoy ni programado
            var patente = new RecurringTransaction(account.Id, services.Id, "Patente", 50000,
                new RecurrencePattern(RecurrenceFrequency.Once, new DateOnly(2026, 11, 10)),
                new DateOnly(2026, 11, 10));
            var cafe = new RecurringTransaction(account.Id, services.Id, "Café", 3000,
                new RecurrencePattern(RecurrenceFrequency.Once, Today.AddDays(1)), Today);

            await AddRules(cancellationToken, patente, cafe);
            await StoreDueOccurrences(cancellationToken, patente, cafe);

            // Act
            var result = await _handler.Get(account.Id, cancellationToken);

            // Assert: la patente va al final, después de lo que viene, con su Vencida contada y sin ocurrencia
            Assert.Equal(
                [
                    ("Café", Today.AddDays(1), 0),
                    ("Patente", (DateOnly?)null, 1),
                ],
                result.Select(x => (x.Description, x.NextOccurrence?.DueDate, x.OverdueCount)));
            Assert.Equal(50000, result[^1].PlannedAmount);
        }

        [Fact]
        public async Task Get_WithACancelledRuleWithOverdue_DoesNotReturnIt()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await AddAccount("Cuenta cancelada", cancellationToken);
            var services = await AddCategory("Servicios", isIncome: false, cancellationToken);

            // Mensual día 16 con el 16/11 vencido, cancelada hoy: es un estado de fin
            var gimnasio = new RecurringTransaction(account.Id, services.Id, "Gimnasio", 30000,
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [16]),
                new DateOnly(2026, 11, 1));

            await AddRules(cancellationToken, gimnasio);
            await StoreDueOccurrences(cancellationToken, gimnasio);
            gimnasio.Cancel(Today);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            // Act
            var result = await _handler.Get(account.Id, cancellationToken);

            // Assert
            Assert.Empty(result);
        }

        [Fact]
        public async Task Get_WithMoreThanFiveRules_ReturnsTheFiveClosest()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await AddAccount("Cuenta seis reglas", cancellationToken);
            var services = await AddCategory("Servicios", isIncome: false, cancellationToken);

            // Seis reglas de una vez, una por día desde mañana, guardadas en desorden
            var rules = new[] { 6, 3, 1, 5, 2, 4 }
                .Select(days => new RecurringTransaction(account.Id, services.Id, $"En {days} días", 1000,
                    new RecurrencePattern(RecurrenceFrequency.Once, Today.AddDays(days)), Today))
                .ToArray();

            await AddRules(cancellationToken, rules);

            // Act
            var result = await _handler.Get(account.Id, cancellationToken);

            // Assert
            Assert.Equal(
                ["En 1 días", "En 2 días", "En 3 días", "En 4 días", "En 5 días"],
                result.Select(x => x.Description));
        }

        /// <summary>
        /// Crea una regla con sus Vencidas guardadas con una cuenta, y después la edita para pagar desde
        /// otra: lo guardado no cambia. Cada cuenta lleva la descripción de la regla en el nombre.
        /// </summary>
        private async Task<(Account OldAccount, Account NewAccount)> AddRuleThatChangedAccountAfterItsOverdue(
            string description,
            RecurrencePattern pattern,
            CancellationToken cancellationToken)
        {
            var oldAccount = await AddAccount($"Cuenta vieja de {description}", cancellationToken);
            var newAccount = await AddAccount($"Cuenta nueva de {description}", cancellationToken);
            var services = await AddCategory("Servicios", isIncome: false, cancellationToken);

            var rule = new RecurringTransaction(oldAccount.Id, services.Id, description, 25000, pattern, pattern.StartDate);

            await AddRules(cancellationToken, rule);
            await StoreDueOccurrences(cancellationToken, rule);

            rule.Update(newAccount.Id, services.Id, description, 25000, pattern, Today, autoConfirm: false);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            return (oldAccount, newAccount);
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

        private async Task<Category> AddCategory(string name, bool isIncome, CancellationToken cancellationToken)
        {
            var category = new Category(name, new Icon("home", "#FFFFFF"), isIncome);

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
