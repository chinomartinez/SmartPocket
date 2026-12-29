using SmartPocket.Domain;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.Transactions;
using SmartPocket.Domain.Transfers;
using SmartPocket.Features.Reports.Breakdown;
using SmartPocket.Features.Reports.GroupTransactions;
using SmartPocket.Features.Reports.Shared;
using SmartPocket.Features.Transactions.Shared;
using SmartPocket.SharedKernel.Results;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.Reports.GroupTransactions
{
    [IntegrationTest]
    public class ReportGroupTransactionsQueryHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private static readonly DateOnly April = new(2026, 4, 1);

        private readonly IntegrationTestFixture _fixture;

        public ReportGroupTransactionsQueryHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task Get_WithACategory_ReturnsItsManualTransactionsAndTheOnesOfItsOccurrences()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(
                _fixture, "Grupo categoría", cancellationToken);

            // Act
            var result = await CreateHandler().Get(
                CreateRequest(scenario.MonthStart, CategoryGroup(scenario.ExpenseCategory), scenario.Account),
                cancellationToken);

            // Assert
            Assert.Equal(2, result.Value!.Count);

            var manual = result.Value.Single(x => x.Id == scenario.ManualExpense.Id);
            Assert.Equal(TransactionSourceType.ManualEntry, manual.Origin);
            Assert.Equal("Grupo categoría gastos", manual.Category!.Name);
            Assert.Equal("Supermercado", manual.Description);
            Assert.Equal(scenario.Account.Name, manual.Account.Name);
            Assert.Equal(scenario.Today, manual.EffectiveDate);
            Assert.Equal(1000, manual.Money.Amount);
            Assert.Equal("ARS", manual.Money.CurrencyCode);

            var occurrence = result.Value.Single(x => x.Id == scenario.Occurrence.TransactionId);
            Assert.Equal(TransactionSourceType.RecurringTransaction, occurrence.Origin);
            Assert.Equal(scenario.Occurrence.Rule.Id, occurrence.Occurrence!.RecurringTransactionId);
            Assert.Equal(scenario.Occurrence.DueDate, occurrence.Occurrence.DueDate);
        }

        [Fact]
        public async Task Get_WithTheCreditCard_ReturnsTheStatementPayments()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(
                _fixture, "Grupo tarjeta", cancellationToken);

            // Act
            var result = await CreateHandler().Get(
                CreateRequest(
                    scenario.MonthStart, new ReportGroup { Kind = ReportGroupKind.CreditCard }, scenario.Account),
                cancellationToken);

            // Assert
            var payment = Assert.Single(result.Value!);
            Assert.Equal(scenario.PaidStatement.TransactionId, payment.Id);
            Assert.Equal(scenario.PaidStatement.Statement.Id, payment.StatementPayment!.StatementId);
            Assert.Equal(scenario.PaidStatement.CreditCard.Id, payment.StatementPayment.CreditCardId);
            Assert.Equal(50_000, payment.Money.Amount);
        }

        /// <summary>
        /// 200.000 transferidos de Banco a Mercado Pago. Con las dos cuentas elegidas no cuenta; con una
        /// sola, cuenta de su lado.
        /// </summary>
        [Theory]
        [InlineData(true, true, false, null)]
        [InlineData(true, true, true, null)]
        [InlineData(true, false, false, "Mercado Pago")]
        [InlineData(true, false, true, null)]
        [InlineData(false, true, true, "Banco")]
        [InlineData(false, true, false, null)]
        public async Task Get_WithTheTransfers_ReturnsTheOnesOfTheTypeThatCount(
            bool selectsBank, bool selectsWallet, bool isIncome, string? expectedOtherAccount)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var name = $"Grupo transferencias {selectsBank} {selectsWallet} {isIncome}";
            var bank = await AddAccount($"{name} Banco", cancellationToken);
            var wallet = await AddAccount($"{name} Mercado Pago", cancellationToken);
            _fixture.SmartPocketContext.AddEntity(
                new Transfer(bank.Id, wallet.Id, 200_000, new DateOnly(2026, 4, 10)));
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            var selected = new List<Account>();
            if (selectsBank) selected.Add(bank);
            if (selectsWallet) selected.Add(wallet);
            var request = CreateRequest(
                April, new ReportGroup { Kind = ReportGroupKind.Transfers }, [.. selected]);
            request.IsIncome = isIncome;

            // Act
            var result = await CreateHandler().Get(request, cancellationToken);

            // Assert
            if (expectedOtherAccount == null)
            {
                Assert.Empty(result.Value!);
                return;
            }

            var transfer = Assert.Single(result.Value!);
            Assert.Equal($"{name} {expectedOtherAccount}", transfer.Transfer!.OtherAccount.Name);
            Assert.Equal(isIncome, transfer.IsIncome);
            Assert.Equal(200_000, transfer.Money.Amount);
        }

        [Fact]
        public async Task Get_WithSeveralAccounts_ReturnsTheOnesOfThePeriodFromNewestToOldest()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: el primer y el último día de abril, los días que los rodean y otra categoría
            var bank = await AddAccount("Grupo orden Banco", cancellationToken);
            var wallet = await AddAccount("Grupo orden Mercado Pago", cancellationToken);
            var market = await AddCategory("Grupo orden supermercado", cancellationToken);
            var leisure = await AddCategory("Grupo orden ocio", cancellationToken);
            await AddExpense(bank, market, "1 de abril", new DateOnly(2026, 4, 1), cancellationToken);
            await AddExpense(wallet, market, "30 de abril", new DateOnly(2026, 4, 30), cancellationToken);
            await AddExpense(bank, market, "15 de abril, primera", new DateOnly(2026, 4, 15), cancellationToken);
            await AddExpense(bank, market, "15 de abril, segunda", new DateOnly(2026, 4, 15), cancellationToken);
            await AddExpense(bank, market, "31 de marzo", new DateOnly(2026, 3, 31), cancellationToken);
            await AddExpense(bank, market, "1 de mayo", new DateOnly(2026, 5, 1), cancellationToken);
            await AddExpense(bank, leisure, "Cine", new DateOnly(2026, 4, 15), cancellationToken);

            // Act
            var result = await CreateHandler().Get(
                CreateRequest(April, CategoryGroup(market), bank, wallet), cancellationToken);

            // Assert
            Assert.Equal(
                ["30 de abril", "15 de abril, segunda", "15 de abril, primera", "1 de abril"],
                result.Value!.Select(x => x.Description));
        }

        [Fact]
        public async Task Get_ByYear_ReturnsTheOnesOfTheWholeYear()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await AddAccount("Grupo año", cancellationToken);
            var category = await AddCategory("Grupo año supermercado", cancellationToken);
            await AddExpense(account, category, "2024", new DateOnly(2024, 12, 31), cancellationToken);
            await AddExpense(account, category, "Enero", new DateOnly(2025, 1, 1), cancellationToken);
            await AddExpense(account, category, "Diciembre", new DateOnly(2025, 12, 31), cancellationToken);
            await AddExpense(account, category, "2026", new DateOnly(2026, 1, 1), cancellationToken);
            var request = CreateRequest(new DateOnly(2025, 1, 1), CategoryGroup(category), account);
            request.Grouping = ReportGrouping.Year;

            // Act
            var result = await CreateHandler().Get(request, cancellationToken);

            // Assert
            Assert.Equal(["Diciembre", "Enero"], result.Value!.Select(x => x.Description));
        }

        [Theory]
        [InlineData(ReportGrouping.Month)]
        [InlineData(ReportGrouping.Year)]
        public async Task Get_WithEveryGroupOfTheBreakdown_AddsUpToItsAmount(ReportGrouping grouping)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(
                _fixture, $"Grupo y desglose {grouping}", cancellationToken);
            var context = _fixture.SmartPocketContext;
            var breakdown = await new ReportBreakdownQueryHandler(
                    context, new ReportBreakdownRequestValidator(context))
                .Get(
                    new ReportBreakdownRequest
                    {
                        AccountIds = [scenario.Account.Id],
                        Grouping = grouping,
                        PeriodStart = scenario.MonthStart,
                    },
                    cancellationToken);

            // Act
            var totals = new List<(ReportGroupKind Kind, decimal Amount)>();
            foreach (var group in breakdown.Value!)
            {
                var request = CreateRequest(
                    scenario.MonthStart,
                    new ReportGroup { Kind = group.Kind, CategoryId = group.Category?.Id },
                    scenario.Account);
                request.Grouping = grouping;
                var transactions = await CreateHandler().Get(request, cancellationToken);

                totals.Add((group.Kind, transactions.Value!.Sum(x => x.Money.Amount)));
            }

            // Assert
            Assert.Equal(3, totals.Count);
            Assert.Equal(breakdown.Value!.Select(x => (x.Kind, x.Amount)), totals);
        }

        [Fact]
        public async Task Get_WithAnAccountThatDoesNotExist_ReturnsError()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await AddAccount("Grupo cuenta que existe", cancellationToken);
            var request = CreateRequest(April, new ReportGroup { Kind = ReportGroupKind.Transfers }, account);
            request.AccountIds.Add(999_999);

            // Act
            var result = await CreateHandler().Get(request, cancellationToken);

            // Assert
            AssertError(result, "AccountIds", "Alguna de las cuentas elegidas no existe.");
        }

        [Fact]
        public async Task Get_WithAccountsOfDifferentCurrency_ReturnsError()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var pesos = await AddAccount("Grupo pesos", cancellationToken);
            var dollars = new Account(
                "Grupo dólares", new Icon("wallet", "#FFFFFF"), "USD",
                initialBalance: 0, includeInBalanceGlobal: true, isPrincipal: false);
            _fixture.SmartPocketContext.AddEntity(dollars);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            // Act
            var result = await CreateHandler().Get(
                CreateRequest(April, new ReportGroup { Kind = ReportGroupKind.Transfers }, pesos, dollars),
                cancellationToken);

            // Assert
            AssertError(result, "AccountIds", "Las cuentas elegidas tienen que ser de la misma moneda.");
        }

        private ReportGroupTransactionsQueryHandler CreateHandler()
        {
            var context = _fixture.SmartPocketContext;

            return new ReportGroupTransactionsQueryHandler(
                context, new ReportGroupTransactionsRequestValidator(context));
        }

        private static ReportGroupTransactionsRequest CreateRequest(
            DateOnly periodStart, ReportGroup? group, params Account[] accounts)
        {
            return new ReportGroupTransactionsRequest
            {
                AccountIds = accounts.Select(x => x.Id).ToList(),
                Grouping = ReportGrouping.Month,
                PeriodStart = periodStart,
                Group = group,
            };
        }

        private static ReportGroup CategoryGroup(Category category) =>
            new() { Kind = ReportGroupKind.Category, CategoryId = category.Id };

        private Task<Account> AddAccount(string name, CancellationToken cancellationToken) =>
            RecurringTestData.AddAccount(_fixture, name, cancellationToken);

        private Task<Category> AddCategory(string name, CancellationToken cancellationToken) =>
            RecurringTestData.AddCategory(_fixture, name, cancellationToken);

        private async Task AddExpense(
            Account account,
            Category category,
            string description,
            DateOnly effectiveDate,
            CancellationToken cancellationToken)
        {
            _fixture.SmartPocketContext.AddEntity(Transaction.CreateAsManualEntry(
                account.Id, category.Id, 100, effectiveDate, isIncome: false, description));
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);
        }

        private static void AssertError(
            ResultWithErrors<List<TransactionRowDTO>> result, string expectedProperty, string expectedMessage)
        {
            Assert.True(result.IsFailure);
            var error = Assert.Single(result.Error!);
            Assert.Equal(expectedProperty, error.PropertyName);
            Assert.Equal(expectedMessage, error.Message);
        }
    }
}
