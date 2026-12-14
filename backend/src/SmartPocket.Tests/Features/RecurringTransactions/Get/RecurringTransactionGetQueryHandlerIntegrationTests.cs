using SmartPocket.Domain;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.Get;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.RecurringTransactions.Get
{
    [IntegrationTest]
    public class RecurringTransactionGetQueryHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private static readonly DateTimeOffset Now = new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);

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
        public async Task GetAll_WithSeveralPatterns_ReturnsNextDueDateAccountAndCurrency()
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

            // Assert
            Assert.Equal(4, result.Count);
            Assert.Equal("Patente", result[^1].Description);

            var internet = result.First(x => x.Description == "Internet");
            Assert.Equal(new DateOnly(2026, 12, 16), internet.NextDueDate);
            Assert.Equal("Cuenta próximos", internet.Account.Name);
            Assert.Equal("Servicios", internet.Category.Name);
            Assert.Equal("ARS", internet.Currency.Code);
            Assert.False(internet.IsIncome);

            var salary = result.First(x => x.Description == "Sueldo");
            Assert.Equal(new DateOnly(2027, 1, 15), salary.NextDueDate);
            Assert.True(salary.IsIncome); // El tipo sale de la categoría

            var classes = result.First(x => x.Description == "Clases");
            Assert.Equal(new DateOnly(2026, 11, 30), classes.NextDueDate);
            Assert.Equal(RecurrenceFrequency.Weekly, classes.Frequency);
            Assert.Equal(2, classes.Interval);
            Assert.Equal([DayOfWeek.Monday, DayOfWeek.Thursday], classes.DaysOfWeek);

            var licensePlate = result.First(x => x.Description == "Patente");
            Assert.Null(licensePlate.NextDueDate);
        }
    }
}
