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
                new FixedTimeProvider(Now));
        }

        [Fact]
        public async Task GetAll_WithMonthlyRules_ReturnsNextDueDateAccountAndCurrency()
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

            _fixture.SmartPocketContext.AddEntity(account);
            _fixture.SmartPocketContext.AddEntity(category);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            var pastRule = new RecurringTransaction(
                accountId: account.Id,
                categoryId: category.Id,
                isIncome: false,
                description: "Internet",
                plannedAmount: 25000,
                firstDueDate: new DateOnly(2026, 8, 16));

            var futureRule = new RecurringTransaction(
                accountId: account.Id,
                categoryId: category.Id,
                isIncome: true,
                description: "Sueldo",
                plannedAmount: 800000,
                firstDueDate: new DateOnly(2027, 1, 15));

            _fixture.SmartPocketContext.AddEntity(pastRule);
            _fixture.SmartPocketContext.AddEntity(futureRule);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            // Act
            var result = await _handler.GetAll(cancellationToken);

            // Assert
            Assert.Equal(2, result.Count);

            var internet = result.First(x => x.Description == "Internet");
            Assert.Equal(new DateOnly(2026, 12, 16), internet.NextDueDate);
            Assert.Equal("Cuenta próximos", internet.Account.Name);
            Assert.Equal("Servicios", internet.Category.Name);
            Assert.Equal("ARS", internet.Currency.Code);

            var salary = result.First(x => x.Description == "Sueldo");
            Assert.Equal(new DateOnly(2027, 1, 15), salary.NextDueDate);
            Assert.True(salary.IsIncome);
        }
    }
}
