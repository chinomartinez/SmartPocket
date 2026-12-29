using SmartPocket.Domain;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.Transactions;
using SmartPocket.Domain.Transfers;
using SmartPocket.Features.Reports.Breakdown;
using SmartPocket.Features.Reports.Evolution;
using SmartPocket.Features.Reports.Shared;
using SmartPocket.SharedKernel.Results;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.Reports.Breakdown
{
    [IntegrationTest]
    public class ReportBreakdownQueryHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private readonly IntegrationTestFixture _fixture;

        public ReportBreakdownQueryHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task Get_WithTheExpensesOfEveryOrigin_ReturnsOneGroupOfEachKindFromHighestToLowest()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(
                _fixture, "Desglose gastos", cancellationToken);

            // Act
            var result = await CreateHandler().Get(
                CreateRequest(ReportGrouping.Month, scenario.MonthStart, isIncome: false, scenario.Account),
                cancellationToken);

            // Assert: la categoría junta el gasto manual (1.000) y el pago de la ocurrencia (25.000)
            Assert.Collection(
                result.Value!,
                creditCard => AssertGroupWithoutCategory(creditCard, ReportGroupKind.CreditCard, 50_000),
                transfers => AssertGroupWithoutCategory(transfers, ReportGroupKind.Transfers, 40_000),
                category =>
                {
                    Assert.Equal(ReportGroupKind.Category, category.Kind);
                    Assert.Equal(26_000, category.Amount);
                    Assert.Equal(scenario.ExpenseCategory.Id, category.Category!.Id);
                    Assert.Equal("Desglose gastos gastos", category.Category.Name);
                    Assert.Equal("cart", category.Category.Icon.Code);
                    Assert.Equal("#FFFFFF", category.Category.Icon.ColorHex);
                });
        }

        [Fact]
        public async Task Get_WithIncomes_ReturnsOnlyTheirGroups()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(
                _fixture, "Desglose ingresos", cancellationToken);

            // Act
            var result = await CreateHandler().Get(
                CreateRequest(ReportGrouping.Month, scenario.MonthStart, isIncome: true, scenario.Account),
                cancellationToken);

            // Assert
            var salary = Assert.Single(result.Value!);
            Assert.Equal(scenario.IncomeCategory.Id, salary.Category!.Id);
            Assert.Equal(2000, salary.Amount);
        }

        [Fact]
        public async Task Get_WithSeveralCategories_ReturnsThemFromHighestToLowest()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var date = new DateOnly(2026, 4, 10);
            var account = await AddAccount("Desglose orden", cancellationToken);
            var transport = await AddCategory("Desglose transporte", cancellationToken);
            var market = await AddCategory("Desglose supermercado", cancellationToken);
            var leisure = await AddCategory("Desglose ocio", cancellationToken);
            await AddExpense(account, transport, 900, date, cancellationToken);
            await AddExpense(account, market, 700, date, cancellationToken);
            await AddExpense(account, market, 800.50m, date, cancellationToken);
            await AddExpense(account, leisure, 1000, date, cancellationToken);

            // Act
            var result = await CreateHandler().Get(
                CreateRequest(ReportGrouping.Month, new DateOnly(2026, 4, 1), isIncome: false, account),
                cancellationToken);

            // Assert
            Assert.Equal(
                [("Desglose supermercado", 1500.50m), ("Desglose ocio", 1000m), ("Desglose transporte", 900m)],
                result.Value!.Select(x => (x.Category!.Name, x.Amount)));
        }

        [Theory]
        [InlineData(ReportGrouping.Month, "2026-02-01", 30)]
        [InlineData(ReportGrouping.Month, "2026-03-01", 0)]
        [InlineData(ReportGrouping.Year, "2026-01-01", 230)]
        public async Task Get_WithTransactionsInOtherPeriods_AddsOnlyTheOnesOfThePeriod(
            ReportGrouping grouping, string periodStart, decimal expected)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: el primer y el último día de febrero, y los días que los rodean
            var name = $"Desglose período {grouping} {periodStart}";
            var account = await AddAccount(name, cancellationToken);
            var category = await AddCategory(name, cancellationToken);
            await AddExpense(account, category, 1000, new DateOnly(2025, 12, 31), cancellationToken);
            await AddExpense(account, category, 200, new DateOnly(2026, 1, 31), cancellationToken);
            await AddExpense(account, category, 10, new DateOnly(2026, 2, 1), cancellationToken);
            await AddExpense(account, category, 20, new DateOnly(2026, 2, 28), cancellationToken);

            // Act
            var result = await CreateHandler().Get(
                CreateRequest(grouping, DateOnly.Parse(periodStart), isIncome: false, account),
                cancellationToken);

            // Assert
            Assert.Equal(expected, result.Value!.Sum(x => x.Amount));
        }

        [Theory]
        [InlineData(ReportGrouping.Month)]
        [InlineData(ReportGrouping.Year)]
        public async Task Get_InEveryPeriod_AddsUpToTheEvolution(ReportGrouping grouping)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(
                _fixture, $"Desglose y evolución {grouping}", cancellationToken);
            var context = _fixture.SmartPocketContext;
            var now = new DateTimeOffset(scenario.Today, new TimeOnly(12, 0), TimeSpan.Zero);
            var evolution = await new ReportEvolutionQueryHandler(
                    context, new ReportEvolutionRequestValidator(context), TestUserClock.At(now))
                .Get(
                    new ReportEvolutionRequest { AccountIds = [scenario.Account.Id], Grouping = grouping },
                    cancellationToken);

            // Act
            var totals = new List<(DateOnly PeriodStart, decimal Income, decimal Expense)>();
            foreach (var period in evolution.Value!)
            {
                var income = await CreateHandler().Get(
                    CreateRequest(grouping, period.PeriodStart, isIncome: true, scenario.Account), cancellationToken);
                var expense = await CreateHandler().Get(
                    CreateRequest(grouping, period.PeriodStart, isIncome: false, scenario.Account), cancellationToken);

                totals.Add((period.PeriodStart, income.Value!.Sum(x => x.Amount), expense.Value!.Sum(x => x.Amount)));
            }

            // Assert
            Assert.NotEmpty(totals);
            Assert.Equal(evolution.Value!.Select(x => (x.PeriodStart, x.Income, x.Expense)), totals);
        }

        /// <summary>
        /// 200.000 transferidos de Banco a Mercado Pago.
        /// </summary>
        [Theory]
        [InlineData(true, true, true, 0)]
        [InlineData(true, true, false, 0)]
        [InlineData(true, false, true, 0)]
        [InlineData(true, false, false, 200_000)]
        [InlineData(false, true, true, 200_000)]
        [InlineData(false, true, false, 0)]
        public async Task Get_WithATransferBetweenAccounts_ShowsItOnlyWhenOneOfThemIsNotSelected(
            bool selectsBank, bool selectsWallet, bool isIncome, decimal expectedAmount)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var name = $"Desglose transferencia {selectsBank} {selectsWallet} {isIncome}";
            var bank = await AddAccount($"{name} Banco", cancellationToken);
            var wallet = await AddAccount($"{name} Mercado Pago", cancellationToken);
            _fixture.SmartPocketContext.AddEntity(
                new Transfer(bank.Id, wallet.Id, 200_000, new DateOnly(2026, 4, 10)));
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            var selected = new List<Account>();
            if (selectsBank) selected.Add(bank);
            if (selectsWallet) selected.Add(wallet);

            // Act
            var result = await CreateHandler().Get(
                CreateRequest(ReportGrouping.Month, new DateOnly(2026, 4, 1), isIncome, [.. selected]),
                cancellationToken);

            // Assert
            AssertOnlyTransfers(result, expectedAmount);
        }

        [Fact]
        public async Task Get_WithAnAccountThatDoesNotExist_ReturnsError()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await AddAccount("Desglose cuenta que existe", cancellationToken);
            var request = CreateRequest(
                ReportGrouping.Month, new DateOnly(2026, 4, 1), isIncome: false, account);
            request.AccountIds.Add(999_999);

            // Act
            var result = await CreateHandler().Get(request, cancellationToken);

            // Assert
            AssertError(
                result, nameof(ReportBreakdownRequest.AccountIds), "Alguna de las cuentas elegidas no existe.");
        }

        [Fact]
        public async Task Get_WithAccountsOfDifferentCurrency_ReturnsError()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var pesos = await AddAccount("Desglose pesos", cancellationToken);
            var dollars = new Account(
                "Desglose dólares", new Icon("wallet", "#FFFFFF"), "USD",
                initialBalance: 0, includeInBalanceGlobal: true, isPrincipal: false);
            _fixture.SmartPocketContext.AddEntity(dollars);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            // Act
            var result = await CreateHandler().Get(
                CreateRequest(ReportGrouping.Month, new DateOnly(2026, 4, 1), isIncome: false, pesos, dollars),
                cancellationToken);

            // Assert
            AssertError(
                result,
                nameof(ReportBreakdownRequest.AccountIds),
                "Las cuentas elegidas tienen que ser de la misma moneda.");
        }

        private ReportBreakdownQueryHandler CreateHandler()
        {
            var context = _fixture.SmartPocketContext;

            return new ReportBreakdownQueryHandler(context, new ReportBreakdownRequestValidator(context));
        }

        private static ReportBreakdownRequest CreateRequest(
            ReportGrouping grouping, DateOnly periodStart, bool isIncome, params Account[] accounts)
        {
            return new ReportBreakdownRequest
            {
                AccountIds = accounts.Select(x => x.Id).ToList(),
                Grouping = grouping,
                PeriodStart = periodStart,
                IsIncome = isIncome,
            };
        }

        private Task<Account> AddAccount(string name, CancellationToken cancellationToken) =>
            RecurringTestData.AddAccount(_fixture, name, cancellationToken);

        private Task<Category> AddCategory(string name, CancellationToken cancellationToken) =>
            RecurringTestData.AddCategory(_fixture, name, cancellationToken);

        private async Task AddExpense(
            Account account,
            Category category,
            decimal amount,
            DateOnly effectiveDate,
            CancellationToken cancellationToken)
        {
            _fixture.SmartPocketContext.AddEntity(Transaction.CreateAsManualEntry(
                account.Id, category.Id, amount, effectiveDate, isIncome: false, "Compra"));
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);
        }

        private static void AssertOnlyTransfers(
            ResultWithErrors<List<ReportBreakdownGroupDTO>> result, decimal expectedAmount)
        {
            if (expectedAmount == 0)
            {
                Assert.Empty(result.Value!);
                return;
            }

            AssertGroupWithoutCategory(Assert.Single(result.Value!), ReportGroupKind.Transfers, expectedAmount);
        }

        private static void AssertError(
            ResultWithErrors<List<ReportBreakdownGroupDTO>> result, string expectedProperty, string expectedMessage)
        {
            Assert.True(result.IsFailure);
            var error = Assert.Single(result.Error!);
            Assert.Equal(expectedProperty, error.PropertyName);
            Assert.Equal(expectedMessage, error.Message);
        }

        private static void AssertGroupWithoutCategory(
            ReportBreakdownGroupDTO group, ReportGroupKind kind, decimal amount)
        {
            Assert.Equal(kind, group.Kind);
            Assert.Equal(amount, group.Amount);
            Assert.Null(group.Category);
        }
    }
}
