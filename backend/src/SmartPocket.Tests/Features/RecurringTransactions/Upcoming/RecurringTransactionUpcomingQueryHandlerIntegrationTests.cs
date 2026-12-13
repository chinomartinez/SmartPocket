using SmartPocket.Domain;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.Upcoming;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.RecurringTransactions.Upcoming
{
    [IntegrationTest]
    public class RecurringTransactionUpcomingQueryHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        // Hoy: sábado 2026-11-21 en Buenos Aires
        private static readonly DateTimeOffset Now = new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);
        private static readonly DateOnly Today = new(2026, 11, 21);

        private readonly IntegrationTestFixture _fixture;
        private readonly RecurringTransactionUpcomingQueryHandler _handler;

        public RecurringTransactionUpcomingQueryHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;

            var userClock = TestUserClock.At(Now);
            _handler = new RecurringTransactionUpcomingQueryHandler(
                fixture.SmartPocketContext,
                new RecurringTransactionUpcomingRequestValidator(userClock),
                userClock);
        }

        [Fact]
        public async Task GetUpcoming_WithSeveralRules_ReturnsScheduledFromTodayToTheGivenDateOrderedByDate()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await AddAccount("Cuenta próximos", cancellationToken);
            var services = await AddCategory("Servicios", isIncome: false, cancellationToken);

            await AddRules(cancellationToken,
                // Mensual día 16: el 16/11 ya pasó; el 16/12 es el límite "hasta" (incluido)
                new RecurringTransaction(account.Id, services.Id, "Internet", 25000,
                    new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 8, 10), DaysOfMonth: [16])),
                // Todos los lunes
                new RecurringTransaction(account.Id, services.Id, "Clases", 10000,
                    new RecurrencePattern(RecurrenceFrequency.Weekly, new DateOnly(2026, 11, 2), DaysOfWeek: [DayOfWeek.Monday])),
                // Vence hoy
                new RecurringTransaction(account.Id, services.Id, "Café", 3000,
                    new RecurrencePattern(RecurrenceFrequency.Once, Today)),
                // Ya pasó
                new RecurringTransaction(account.Id, services.Id, "Patente", 50000,
                    new RecurrencePattern(RecurrenceFrequency.Once, new DateOnly(2026, 11, 10))),
                // Después del período
                new RecurringTransaction(account.Id, services.Id, "Seguro", 90000,
                    new RecurrencePattern(RecurrenceFrequency.Yearly, new DateOnly(2027, 3, 1))));

            var request = new RecurringTransactionUpcomingRequest
            {
                To = new DateOnly(2026, 12, 16),
                AccountId = account.Id,
            };

            // Act
            var result = await _handler.GetUpcoming(request, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(
                [
                    ("Café", new DateOnly(2026, 11, 21)),
                    ("Clases", new DateOnly(2026, 11, 23)),
                    ("Clases", new DateOnly(2026, 11, 30)),
                    ("Clases", new DateOnly(2026, 12, 7)),
                    ("Clases", new DateOnly(2026, 12, 14)),
                    ("Internet", new DateOnly(2026, 12, 16)),
                ],
                result.Value.Select(x => (x.Description, x.DueDate)));

            Assert.All(result.Value, x => Assert.Equal(OccurrenceStatus.Scheduled, x.Status));

            var internet = result.Value[^1];
            Assert.True(internet.RecurringTransactionId > 0);
            Assert.Equal(25000, internet.PlannedAmount);
            Assert.False(internet.IsIncome);
            Assert.Equal("ARS", internet.Currency.Code);
            Assert.Equal("Cuenta próximos", internet.Account.Name);
            Assert.Equal("Servicios", internet.Category.Name);
            Assert.Equal("home", internet.Category.Icon.Code);
        }

        public enum Filter { Income, Expense, Category, Search, SearchAccented }

        [Theory]
        [InlineData(Filter.Income, new[] { "Sueldo" })]
        [InlineData(Filter.Expense, new[] { "Luz ÁREA común", "Netflix" })]
        [InlineData(Filter.Category, new[] { "Netflix" })]
        [InlineData(Filter.Search, new[] { "Netflix" })] // Sin distinguir mayúsculas
        [InlineData(Filter.SearchAccented, new[] { "Luz ÁREA común" })] // También con tildes
        public async Task GetUpcoming_WithFilter_ReturnsOnlyMatchingRules(Filter filter, string[] expected)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await AddAccount($"Cuenta filtro {filter}", cancellationToken);
            var services = await AddCategory("Servicios", isIncome: false, cancellationToken);
            var subscriptions = await AddCategory("Suscripciones", isIncome: false, cancellationToken);
            var salary = await AddCategory("Sueldo", isIncome: true, cancellationToken);

            var tomorrow = new RecurrencePattern(RecurrenceFrequency.Once, Today.AddDays(1));

            await AddRules(cancellationToken,
                new RecurringTransaction(account.Id, services.Id, "Luz ÁREA común", 20000, tomorrow),
                new RecurringTransaction(account.Id, subscriptions.Id, "Netflix", 9000, tomorrow),
                new RecurringTransaction(account.Id, salary.Id, "Sueldo", 800000, tomorrow));

            var request = new RecurringTransactionUpcomingRequest
            {
                To = Today.AddDays(7),
                AccountId = account.Id,
                IsIncome = filter switch
                {
                    Filter.Income => true,
                    Filter.Expense => false,
                    _ => null,
                },
                CategoryId = filter == Filter.Category ? subscriptions.Id : null,
                Search = filter switch
                {
                    Filter.Search => "nETf",
                    Filter.SearchAccented => "área",
                    _ => null,
                },
            };

            // Act
            var result = await _handler.GetUpcoming(request, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(expected, result.Value.Select(x => x.Description));
        }

        [Fact]
        public async Task GetUpcoming_WithToBeforeToday_ReturnsError()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var request = new RecurringTransactionUpcomingRequest { To = Today.AddDays(-1) };

            // Act
            var result = await _handler.GetUpcoming(request, cancellationToken);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Contains(result.Error, error => error.Message == "La fecha \"hasta\" no puede ser anterior a hoy.");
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

        private async Task AddRules(CancellationToken cancellationToken, params RecurringTransaction[] rules)
        {
            foreach (var rule in rules)
                _fixture.SmartPocketContext.AddEntity(rule);

            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);
        }
    }
}
