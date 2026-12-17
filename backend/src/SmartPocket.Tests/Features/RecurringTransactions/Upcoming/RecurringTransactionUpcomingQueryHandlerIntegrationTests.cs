using SmartPocket.Domain;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.ConfirmOccurrence;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.RecurringTransactions.SkipOccurrence;
using SmartPocket.Features.RecurringTransactions.Upcoming;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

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
                    new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 8, 10), DaysOfMonth: [16]), Today),
                // Todos los lunes
                new RecurringTransaction(account.Id, services.Id, "Clases", 10000,
                    new RecurrencePattern(RecurrenceFrequency.Weekly, new DateOnly(2026, 11, 2), DaysOfWeek: [DayOfWeek.Monday]), Today),
                // Vence hoy
                new RecurringTransaction(account.Id, services.Id, "Café", 3000,
                    new RecurrencePattern(RecurrenceFrequency.Once, Today), Today),
                // Ya pasó
                new RecurringTransaction(account.Id, services.Id, "Patente", 50000,
                    new RecurrencePattern(RecurrenceFrequency.Once, new DateOnly(2026, 11, 10)), Today),
                // Después del período
                new RecurringTransaction(account.Id, services.Id, "Seguro", 90000,
                    new RecurrencePattern(RecurrenceFrequency.Yearly, new DateOnly(2027, 3, 1)), Today));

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
            Assert.Equal(25000, internet.Amount);
            Assert.False(internet.IsIncome);
            Assert.Equal("ARS", internet.Currency.Code);
            Assert.Equal("Cuenta próximos", internet.Account.Name);
            Assert.Equal("Servicios", internet.Category.Name);
            Assert.Equal("home", internet.Category.Icon.Code);
        }

        [Fact]
        public async Task GetUpcoming_WithStoredPending_ReturnsAllOverdueFirstAndTodaysPendingInThePeriod()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await AddAccount("Cuenta vencidas", cancellationToken);
            var services = await AddCategory("Servicios", isIncome: false, cancellationToken);

            // Mensual día 16, genera desde el 10/08: el 16/08, 16/09, 16/10 y 16/11 vencieron sin resolver
            var internet = new RecurringTransaction(account.Id, services.Id, "Internet", 25000,
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 8, 10), DaysOfMonth: [16]),
                new DateOnly(2026, 8, 10));
            // Diaria desde hoy: hoy ya está guardada
            var cafe = new RecurringTransaction(account.Id, services.Id, "Café", 3000,
                new RecurrencePattern(RecurrenceFrequency.Daily, Today),
                Today);

            await AddRules(cancellationToken, internet, cafe);
            await StoreDueOccurrences(cancellationToken, internet, cafe);

            // El período termina el 22/11, mucho después de las Vencidas
            var request = new RecurringTransactionUpcomingRequest
            {
                To = Today.AddDays(1),
                AccountId = account.Id,
            };

            // Act
            var result = await _handler.GetUpcoming(request, cancellationToken);

            // Assert: todas las Vencidas arriba, cualquiera sea el período; después el período
            Assert.True(result.IsSuccess);
            Assert.Equal(
                [
                    ("Internet", new DateOnly(2026, 8, 16), OccurrenceStatus.Pending),
                    ("Internet", new DateOnly(2026, 9, 16), OccurrenceStatus.Pending),
                    ("Internet", new DateOnly(2026, 10, 16), OccurrenceStatus.Pending),
                    ("Internet", new DateOnly(2026, 11, 16), OccurrenceStatus.Pending),
                    ("Café", Today, OccurrenceStatus.Pending),
                    ("Café", Today.AddDays(1), OccurrenceStatus.Scheduled),
                ],
                result.Value.Select(x => (x.Description, x.DueDate, x.Status)));

            var overdue = result.Value[0];
            Assert.Equal(25000, overdue.Amount);
            Assert.Equal("Cuenta vencidas", overdue.Account.Name);
            Assert.Equal("Servicios", overdue.Category.Name);
            Assert.False(overdue.IsIncome);
        }

        [Fact]
        public async Task GetUpcoming_WithOverdueOfAnotherAccount_FiltersThemToo()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await AddAccount("Cuenta filtrada", cancellationToken);
            var otherAccount = await AddAccount("Otra cuenta", cancellationToken);
            var services = await AddCategory("Servicios", isIncome: false, cancellationToken);

            var yesterday = Today.AddDays(-1);
            var mine = new RecurringTransaction(account.Id, services.Id, "Mía", 1000,
                new RecurrencePattern(RecurrenceFrequency.Once, yesterday), yesterday);
            var other = new RecurringTransaction(otherAccount.Id, services.Id, "Otra", 1000,
                new RecurrencePattern(RecurrenceFrequency.Once, yesterday), yesterday);

            await AddRules(cancellationToken, mine, other);
            await StoreDueOccurrences(cancellationToken, mine, other);

            var request = new RecurringTransactionUpcomingRequest { To = Today, AccountId = account.Id };

            // Act
            var result = await _handler.GetUpcoming(request, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);
            var occurrence = Assert.Single(result.Value);
            Assert.Equal(("Mía", yesterday, OccurrenceStatus.Pending), (occurrence.Description, occurrence.DueDate, occurrence.Status));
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
                new RecurringTransaction(account.Id, services.Id, "Luz ÁREA común", 20000, tomorrow, Today),
                new RecurringTransaction(account.Id, subscriptions.Id, "Netflix", 9000, tomorrow, Today),
                new RecurringTransaction(account.Id, salary.Id, "Sueldo", 800000, tomorrow, Today));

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
        public async Task GetUpcoming_WithAConfirmedInAdvance_ShowsItOnItsDateWithWhatWasPaid()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 25 en pesos; el 25/11 se confirmó por adelantado desde una cuenta
            // en dólares, con otro monto, otra categoría del mismo tipo y otra descripción
            var pesos = await AddAccount("Cuenta pesos cine", cancellationToken);
            var dollars = await AddAccount("Cuenta dólares cine", cancellationToken, currencyCode: "USD");
            var leisure = await AddCategory("Ocio", isIncome: false, cancellationToken);
            var outings = await AddCategory("Salidas", isIncome: false, cancellationToken);

            var rule = new RecurringTransaction(pesos.Id, leisure.Id, "Cine", 12000,
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [25]), Today);
            await AddRules(cancellationToken, rule);

            var userClock = TestUserClock.At(Now);
            var confirmHandler = new OccurrenceConfirmCommandHandler(
                _fixture.SmartPocketContext,
                new OccurrenceConfirmCommandValidator(_fixture.SmartPocketContext, userClock),
                userClock);

            await confirmHandler.Confirm(new OccurrenceConfirmCommand
            {
                RecurringTransactionId = rule.Id,
                DueDate = new DateOnly(2026, 11, 25),
                Amount = 10,
                PaymentDate = new DateOnly(2026, 11, 20),
                AccountId = dollars.Id,
                CategoryId = outings.Id,
                Description = "Cine con amigos",
            }, cancellationToken);

            var request = new RecurringTransactionUpcomingRequest { To = new DateOnly(2026, 12, 31), Search = "cine" };

            // Act
            var result = await _handler.GetUpcoming(request, cancellationToken);

            // Assert: la Confirmada muestra lo pagado, con su fecha de pago (para editarlo); la
            // Programada siguiente, la regla
            Assert.True(result.IsSuccess);
            Assert.Equal(
                [
                    (new DateOnly(2026, 11, 25), OccurrenceStatus.Confirmed, "Cine con amigos", 10m, "USD", dollars.Id, outings.Id, (DateOnly?)new DateOnly(2026, 11, 20)),
                    (new DateOnly(2026, 12, 25), OccurrenceStatus.Scheduled, "Cine", 12000m, "ARS", pesos.Id, leisure.Id, null),
                ],
                result.Value.Select(x => (x.DueDate, x.Status, x.Description, x.Amount, x.Currency.Code, x.Account.Id, x.Category.Id, x.PaymentDate)));
        }

        [Fact]
        public async Task GetUpcoming_WithASkippedInAdvanceTheRuleNoLongerHas_MarksThatItDisappearsOnUndo()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 25; el 25/11 y el 25/12 se omitieron por adelantado y después la
            // regla termina el 30/11, así que ya no genera el 25/12, pero lo guardado se conserva (C10)
            var account = await AddAccount("Cuenta diario", cancellationToken);
            var category = await AddCategory("Diarios", isIncome: false, cancellationToken);

            var rule = new RecurringTransaction(account.Id, category.Id, "Diario del domingo", 8000,
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [25]), Today);
            await AddRules(cancellationToken, rule);

            var skipHandler = new OccurrenceSkipCommandHandler(
                _fixture.SmartPocketContext,
                new OccurrenceSkipCommandValidator(_fixture.SmartPocketContext),
                TestUserClock.At(Now));

            foreach (var dueDate in new[] { new DateOnly(2026, 11, 25), new DateOnly(2026, 12, 25) })
            {
                await skipHandler.Skip(
                    new OccurrenceSkipCommand { RecurringTransactionId = rule.Id, DueDate = dueDate },
                    cancellationToken);
            }

            await OccurrenceTestData.SetEndDate(_fixture, rule.Id, new DateOnly(2026, 11, 30), cancellationToken);

            var request = new RecurringTransactionUpcomingRequest { To = new DateOnly(2026, 12, 31), Search = "diario del domingo" };

            // Act
            var result = await _handler.GetUpcoming(request, cancellationToken);

            // Assert: el 25/12 sigue en su fecha, pero al deshacerlo desaparece
            Assert.True(result.IsSuccess);
            Assert.Equal(
                [
                    (new DateOnly(2026, 11, 25), OccurrenceStatus.Skipped, false),
                    (new DateOnly(2026, 12, 25), OccurrenceStatus.Skipped, true),
                ],
                result.Value.Select(x => (x.DueDate, x.Status, x.DisappearsOnUndo)));
        }

        [Fact]
        public async Task GetUpcoming_WithAutoConfirm_ReturnsWhoConfirmedAndTheAutoConfirmFailedMark()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: diaria desde el 19/11 con confirmación automática, procesada recién hoy (21/11):
            // el 19 y el 20 quedan Vencidas con la marca y hoy se confirma sola
            var account = await AddAccount("Cuenta automática", cancellationToken);
            var services = await AddCategory("Servicios automáticos", isIncome: false, cancellationToken);

            var rule = new RecurringTransaction(account.Id, services.Id, "Diario", 1000,
                new RecurrencePattern(RecurrenceFrequency.Daily, new DateOnly(2026, 11, 19)),
                new DateOnly(2026, 11, 19),
                autoConfirm: true);

            await AddRules(cancellationToken, rule);
            await StoreDueOccurrences(cancellationToken, rule);

            var request = new RecurringTransactionUpcomingRequest
            {
                To = Today.AddDays(1),
                AccountId = account.Id,
            };

            // Act
            var result = await _handler.GetUpcoming(request, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(
                [
                    (new DateOnly(2026, 11, 19), OccurrenceStatus.Pending, (OccurrenceConfirmedBy?)null, true),
                    (new DateOnly(2026, 11, 20), OccurrenceStatus.Pending, null, true),
                    (Today, OccurrenceStatus.Confirmed, OccurrenceConfirmedBy.Automatic, false),
                    (Today.AddDays(1), OccurrenceStatus.Scheduled, null, false),
                ],
                result.Value.Select(x => (x.DueDate, x.Status, x.ConfirmedBy, x.AutoConfirmFailed)));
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

        private async Task<Account> AddAccount(string name, CancellationToken cancellationToken, string currencyCode = "ARS")
        {
            var account = new Account(
                name: name,
                icon: new Icon("wallet", "#FFFFFF"),
                currencyCode: currencyCode,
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
