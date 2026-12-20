using SmartPocket.Domain;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.Get;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.RecurringTransactions.SkipOccurrence;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.RecurringTransactions.Get
{
    [IntegrationTest]
    public class RecurringTransactionGetQueryHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private static readonly DateTimeOffset Now = new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);

        private static readonly DateOnly Today = new(2026, 11, 21);

        private readonly IntegrationTestFixture _fixture;
        private readonly RecurringTransactionGetQueryHandler _handler;

        public RecurringTransactionGetQueryHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
            _handler = new RecurringTransactionGetQueryHandler(
                fixture.SmartPocketContext,
                TestUserClock.At(Now));
        }

        [Fact]
        public async Task GetAll_WithSeveralPatterns_ReturnsNextOccurrenceAccountAndCurrency()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = new Account(
                name: "Cuenta próximos",
                icon: new Icon("wallet", "#FFFFFF"),
                currencyCode: "ARS",
                initialBalance: 0,
                includeInBalanceGlobal: true,
                isPrincipal: false);

            var category = new Category("Servicios", new Icon("home", "#FFFFFF"), isIncome: false);
            var incomeCategory = new Category("Sueldo", new Icon("cash", "#FFFFFF"), isIncome: true);

            _fixture.SmartPocketContext.AddEntity(account);
            _fixture.SmartPocketContext.AddEntity(category);
            _fixture.SmartPocketContext.AddEntity(incomeCategory);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            var pastRule = new RecurringTransaction(
                accountId: account.Id,
                categoryId: category.Id,
                description: "Internet",
                plannedAmount: 25000,
                pattern: new RecurrencePattern(
                    RecurrenceFrequency.Monthly,
                    new DateOnly(2026, 8, 16),
                    DaysOfMonth: [16]),
                generatesFrom: new DateOnly(2026, 11, 21));

            var futureRule = new RecurringTransaction(
                accountId: account.Id,
                categoryId: incomeCategory.Id,
                description: "Sueldo",
                plannedAmount: 800000,
                pattern: new RecurrencePattern(
                    RecurrenceFrequency.Monthly,
                    new DateOnly(2027, 1, 15),
                    DaysOfMonth: [15]),
                generatesFrom: new DateOnly(2026, 11, 21));

            // Lunes y jueves cada 2 semanas desde el lunes 2026-11-02: semanas del 2, 16 y 30 de noviembre
            var weeklyRule = new RecurringTransaction(
                accountId: account.Id,
                categoryId: category.Id,
                description: "Clases",
                plannedAmount: 10000,
                pattern: new RecurrencePattern(
                    RecurrenceFrequency.Weekly,
                    new DateOnly(2026, 11, 2),
                    Interval: 2,
                    DaysOfWeek: [DayOfWeek.Monday, DayOfWeek.Thursday]),
                generatesFrom: new DateOnly(2026, 11, 21));

            var endedOnce = new RecurringTransaction(
                accountId: account.Id,
                categoryId: category.Id,
                description: "Patente",
                plannedAmount: 50000,
                pattern: new RecurrencePattern(RecurrenceFrequency.Once, new DateOnly(2026, 11, 10)),
                generatesFrom: new DateOnly(2026, 11, 21));

            _fixture.SmartPocketContext.AddEntity(pastRule);
            _fixture.SmartPocketContext.AddEntity(futureRule);
            _fixture.SmartPocketContext.AddEntity(weeklyRule);
            _fixture.SmartPocketContext.AddEntity(endedOnce);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            // Act
            var result = await _handler.GetAll(cancellationToken);

            // Assert: la Patente, Finalizada, va al final
            var rules = result.Where(x => x.Account.Id == account.Id).ToList();
            Assert.Equal(4, rules.Count);
            Assert.Equal("Patente", rules[^1].Description);

            var internet = rules.First(x => x.Description == "Internet");
            Assert.Equal(new DateOnly(2026, 12, 16), internet.NextOccurrenceDate);
            Assert.Equal("Cuenta próximos", internet.Account.Name);
            Assert.Equal("Servicios", internet.Category.Name);
            Assert.Equal("ARS", internet.Currency.Code);
            Assert.False(internet.IsIncome);

            var salary = rules.First(x => x.Description == "Sueldo");
            Assert.Equal(new DateOnly(2027, 1, 15), salary.NextOccurrenceDate);
            Assert.True(salary.IsIncome); // El tipo sale de la categoría

            var classes = rules.First(x => x.Description == "Clases");
            Assert.Equal(new DateOnly(2026, 11, 30), classes.NextOccurrenceDate);
            Assert.Equal(RecurrenceFrequency.Weekly, classes.Frequency);
            Assert.Equal(2, classes.Interval);
            Assert.Equal([DayOfWeek.Monday, DayOfWeek.Thursday], classes.DaysOfWeek);

            var licensePlate = rules.First(x => x.Description == "Patente");
            Assert.Null(licensePlate.NextOccurrenceDate);
            Assert.Equal(RecurringTransactionStatus.Finished, licensePlate.Status);
        }

        [Fact]
        public async Task GetAll_WithStoredOccurrences_ReturnsStatusNextOccurrenceAndOverdueCount()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = new Account(
                name: "Cuenta estados",
                icon: new Icon("wallet", "#FFFFFF"),
                currencyCode: "ARS",
                initialBalance: 0,
                includeInBalanceGlobal: true,
                isPrincipal: false);

            var category = new Category("Servicios", new Icon("home", "#FFFFFF"), isIncome: false);

            _fixture.SmartPocketContext.AddEntity(account);
            _fixture.SmartPocketContext.AddEntity(category);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            // Mensual día 16, genera desde el 10/08: vencieron el 16/08, 16/09, 16/10 y 16/11
            var internet = new RecurringTransaction(account.Id, category.Id, "Internet", 25000,
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 8, 10), DaysOfMonth: [16]),
                generatesFrom: new DateOnly(2026, 8, 10));

            // Pago único del 10/12, omitido por adelantado: no le queda nada por resolver
            var licensePlate = new RecurringTransaction(account.Id, category.Id, "Patente", 50000,
                new RecurrencePattern(RecurrenceFrequency.Once, new DateOnly(2026, 12, 10)),
                generatesFrom: Today);

            _fixture.SmartPocketContext.AddEntity(internet);
            _fixture.SmartPocketContext.AddEntity(licensePlate);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            await new DueOccurrenceProcessor(_fixture.SmartPocketContext)
                .AddDueOccurrences(internet, Today, cancellationToken);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            var skipHandler = new OccurrenceSkipCommandHandler(
                _fixture.SmartPocketContext,
                new OccurrenceSkipCommandValidator(_fixture.SmartPocketContext),
                TestUserClock.At(Now));

            // Se omite la Vencida del 16/08 y, por adelantado, la Patente
            await skipHandler.Skip(
                new OccurrenceSkipCommand { RecurringTransactionId = internet.Id, DueDate = new DateOnly(2026, 8, 16) },
                cancellationToken);
            await skipHandler.Skip(
                new OccurrenceSkipCommand { RecurringTransactionId = licensePlate.Id, DueDate = new DateOnly(2026, 12, 10) },
                cancellationToken);

            // Act
            var result = await _handler.GetAll(cancellationToken);

            // Assert
            var rules = result.Where(x => x.Account.Id == account.Id).ToList();

            Assert.Equal(
                [
                    // La próxima es el 16/12, no la Vencida más antigua (16/09)
                    ("Internet", RecurringTransactionStatus.Active, (DateOnly?)new DateOnly(2026, 12, 16), 3),
                    ("Patente", RecurringTransactionStatus.Finished, null, 0),
                ],
                rules.Select(x => (x.Description, x.Status, x.NextOccurrenceDate, x.OverdueCount)));
        }
    }
}
