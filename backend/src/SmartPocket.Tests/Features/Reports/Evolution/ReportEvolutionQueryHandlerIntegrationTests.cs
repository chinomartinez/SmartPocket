using SmartPocket.Domain;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.Transactions;
using SmartPocket.Domain.Transfers;
using SmartPocket.Features.Reports.Evolution;
using SmartPocket.Features.Reports.Shared;
using SmartPocket.SharedKernel.Results;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.Reports.Evolution
{
    [IntegrationTest]
    public class ReportEvolutionQueryHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        // Hoy: 15 de abril de 2026 en Buenos Aires
        private static readonly DateTimeOffset Now = new(2026, 4, 15, 15, 0, 0, TimeSpan.Zero);

        private readonly IntegrationTestFixture _fixture;

        public ReportEvolutionQueryHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task Get_ByMonthWithEveryOrigin_AddsThemAllExceptTheSystemAdjustment()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(_fixture, "Evolución mes", cancellationToken);
            var handler = CreateHandler(NoonOf(scenario.Today));

            // Act
            var result = await handler.Get(
                CreateRequest(ReportGrouping.Month, scenario.Account), cancellationToken);

            // Assert
            Assert.Collection(
                result.Value!,
                previousMonth => AssertPeriod(
                    previousMonth, scenario.MonthStart.AddMonths(-1), income: 0, expense: 4300),
                currentMonth => AssertPeriod(
                    currentMonth, scenario.MonthStart, income: 2000, expense: 116_000));
        }

        [Fact]
        public async Task Get_ByYearWithEveryOrigin_AddsThemAllExceptTheSystemAdjustment()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(_fixture, "Evolución año", cancellationToken);
            var handler = CreateHandler(NoonOf(scenario.Today));

            // Act
            var result = await handler.Get(
                CreateRequest(ReportGrouping.Year, scenario.Account), cancellationToken);

            // Assert: en enero, el mes anterior del escenario cae en otro año
            Assert.Equal(2000, result.Value!.Sum(x => x.Income));
            Assert.Equal(120_300, result.Value!.Sum(x => x.Expense));
            Assert.Equal(new DateOnly(scenario.Today.Year, 1, 1), result.Value!.Last().PeriodStart);
        }

        [Fact]
        public async Task Get_ByMonth_GoesFromTheFirstTransactionToTheCurrentMonthWithTheEmptyOnesInZero()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await AddAccount("Evolución meses vacíos", cancellationToken);
            await AddExpense(account, 100, new DateOnly(2025, 12, 31), cancellationToken);
            await AddExpense(account, 200, new DateOnly(2026, 2, 1), cancellationToken);
            await AddExpense(account, 50, new DateOnly(2026, 2, 28), cancellationToken);

            // Act
            var result = await CreateHandler(Now).Get(
                CreateRequest(ReportGrouping.Month, account), cancellationToken);

            // Assert
            Assert.Collection(
                result.Value!,
                december => AssertPeriod(december, new DateOnly(2025, 12, 1), income: 0, expense: 100),
                january => AssertPeriod(january, new DateOnly(2026, 1, 1), income: 0, expense: 0),
                february => AssertPeriod(february, new DateOnly(2026, 2, 1), income: 0, expense: 250),
                march => AssertPeriod(march, new DateOnly(2026, 3, 1), income: 0, expense: 0),
                april => AssertPeriod(april, new DateOnly(2026, 4, 1), income: 0, expense: 0));
        }

        [Fact]
        public async Task Get_ByYear_AddsTheMonthsOfEachYearWithTheEmptyOnesInZero()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await AddAccount("Evolución años", cancellationToken);
            await AddExpense(account, 100, new DateOnly(2023, 11, 30), cancellationToken);
            await AddExpense(account, 200, new DateOnly(2025, 1, 1), cancellationToken);
            await AddExpense(account, 50, new DateOnly(2025, 12, 31), cancellationToken);

            // Act
            var result = await CreateHandler(Now).Get(
                CreateRequest(ReportGrouping.Year, account), cancellationToken);

            // Assert
            Assert.Collection(
                result.Value!,
                year2023 => AssertPeriod(year2023, new DateOnly(2023, 1, 1), income: 0, expense: 100),
                year2024 => AssertPeriod(year2024, new DateOnly(2024, 1, 1), income: 0, expense: 0),
                year2025 => AssertPeriod(year2025, new DateOnly(2025, 1, 1), income: 0, expense: 250),
                year2026 => AssertPeriod(year2026, new DateOnly(2026, 1, 1), income: 0, expense: 0));
        }

        [Theory]
        [InlineData(ReportGrouping.Month, "2026-12-01")]
        [InlineData(ReportGrouping.Year, "2026-01-01")]
        public async Task Get_WhenItIsAlreadyNextYearInUtc_EndsInTheCurrentPeriodOfTheUser(
            ReportGrouping grouping, string expectedLastPeriod)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: en Buenos Aires todavía es 31 de diciembre de 2026 a las 22
            var account = await AddAccount($"Evolución zona horaria {grouping}", cancellationToken);
            await AddExpense(account, 100, new DateOnly(2026, 2, 1), cancellationToken);
            var handler = CreateHandler(new DateTimeOffset(2027, 1, 1, 1, 0, 0, TimeSpan.Zero));

            // Act
            var result = await handler.Get(CreateRequest(grouping, account), cancellationToken);

            // Assert
            Assert.Equal(DateOnly.Parse(expectedLastPeriod), result.Value!.Last().PeriodStart);
        }

        [Fact]
        public async Task Get_WithOnlyASystemAdjustment_ReturnsNoPeriods()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await AddAccount("Evolución sin transacciones", cancellationToken);
            _fixture.SmartPocketContext.AddEntity(
                Transaction.CreateAsSystemAdjustment(account.Id, 5000, "Saldo inicial"));
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            // Act
            var result = await CreateHandler(DateTimeOffset.UtcNow).Get(
                CreateRequest(ReportGrouping.Month, account), cancellationToken);

            // Assert
            Assert.Empty(result.Value!);
        }

        /// <summary>
        /// El ejemplo de la spec: sueldo de 1.000.000 y gastos de 700.000 en Banco, y 200.000
        /// transferidos de Banco a Mercado Pago.
        /// </summary>
        [Theory]
        [InlineData(true, true, 1_000_000, 700_000)]
        [InlineData(true, false, 1_000_000, 900_000)]
        [InlineData(false, true, 200_000, 0)]
        public async Task Get_WithATransferBetweenAccounts_CountsItOnlyWhenOneOfThemIsNotSelected(
            bool selectsBank, bool selectsWallet, decimal expectedIncome, decimal expectedExpense)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var name = $"Evolución transferencia {selectsBank} {selectsWallet}";
            var date = new DateOnly(2026, 4, 10);
            var bank = await AddAccount($"{name} Banco", cancellationToken);
            var wallet = await AddAccount($"{name} Mercado Pago", cancellationToken);
            await AddIncome(bank, 1_000_000, date, cancellationToken);
            await AddExpense(bank, 700_000, date, cancellationToken);
            _fixture.SmartPocketContext.AddEntity(new Transfer(bank.Id, wallet.Id, 200_000, date));
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            var selected = new List<Account>();
            if (selectsBank) selected.Add(bank);
            if (selectsWallet) selected.Add(wallet);

            // Act
            var result = await CreateHandler(Now).Get(
                CreateRequest(ReportGrouping.Month, [.. selected]), cancellationToken);

            // Assert
            var april = Assert.Single(result.Value!);
            AssertPeriod(april, new DateOnly(2026, 4, 1), expectedIncome, expectedExpense);
        }

        [Theory]
        [InlineData(ReportGroupKind.Category, 4300, 26_000)]
        [InlineData(ReportGroupKind.Transfers, 0, 40_000)]
        [InlineData(ReportGroupKind.CreditCard, 0, 50_000)]
        public async Task Get_WithAGroup_AddsOnlyItsTransactions(
            ReportGroupKind kind, decimal expectedPreviousMonth, decimal expectedCurrentMonth)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(
                _fixture, $"Evolución grupo {kind}", cancellationToken);
            var request = CreateRequest(ReportGrouping.Month, scenario.Account);
            request.Group = new ReportGroup
            {
                Kind = kind,
                CategoryId = kind == ReportGroupKind.Category ? scenario.ExpenseCategory.Id : null,
            };

            // Act
            var result = await CreateHandler(NoonOf(scenario.Today)).Get(request, cancellationToken);

            // Assert
            Assert.Collection(
                result.Value!,
                previousMonth => AssertPeriod(
                    previousMonth, scenario.MonthStart.AddMonths(-1), income: 0, expectedPreviousMonth),
                currentMonth => AssertPeriod(
                    currentMonth, scenario.MonthStart, income: 0, expectedCurrentMonth));
        }

        [Fact]
        public async Task Get_WithAGroup_KeepsTheRangeOfAllTheTransactions()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: la categoría elegida tiene un solo gasto, en febrero, y el primero es de otra
            var account = await AddAccount("Evolución rango con grupo", cancellationToken);
            await AddExpense(account, 100, new DateOnly(2025, 12, 31), cancellationToken);
            var category = await AddExpense(account, 200, new DateOnly(2026, 2, 1), cancellationToken);
            var request = CreateRequest(ReportGrouping.Month, account);
            request.Group = new ReportGroup { Kind = ReportGroupKind.Category, CategoryId = category.Id };

            // Act
            var result = await CreateHandler(Now).Get(request, cancellationToken);

            // Assert
            Assert.Equal(
                [
                    (new DateOnly(2025, 12, 1), 0m),
                    (new DateOnly(2026, 1, 1), 0m),
                    (new DateOnly(2026, 2, 1), 200m),
                    (new DateOnly(2026, 3, 1), 0m),
                    (new DateOnly(2026, 4, 1), 0m),
                ],
                result.Value!.Select(x => (x.PeriodStart, x.Expense)));
        }

        /// <summary>
        /// 200.000 transferidos de Banco a Mercado Pago. "Transferencias" puede ser gasto o ingreso.
        /// </summary>
        [Theory]
        [InlineData(true, true, false, 0, 0)]
        [InlineData(true, true, true, 0, 0)]
        [InlineData(true, false, false, 0, 200_000)]
        [InlineData(true, false, true, 0, 0)]
        [InlineData(false, true, true, 200_000, 0)]
        [InlineData(false, true, false, 0, 0)]
        public async Task Get_WithTheTransfersGroup_AddsTheOnesOfTheTypeThatCount(
            bool selectsBank, bool selectsWallet, bool isIncome, decimal expectedIncome, decimal expectedExpense)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: un gasto en cada cuenta, para que el período exista aunque la transferencia no cuente
            var name = $"Evolución grupo transferencias {selectsBank} {selectsWallet} {isIncome}";
            var date = new DateOnly(2026, 4, 10);
            var bank = await AddAccount($"{name} Banco", cancellationToken);
            var wallet = await AddAccount($"{name} Mercado Pago", cancellationToken);
            await AddExpense(bank, 700, date, cancellationToken);
            await AddExpense(wallet, 500, date, cancellationToken);
            _fixture.SmartPocketContext.AddEntity(new Transfer(bank.Id, wallet.Id, 200_000, date));
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            var selected = new List<Account>();
            if (selectsBank) selected.Add(bank);
            if (selectsWallet) selected.Add(wallet);
            var request = CreateRequest(ReportGrouping.Month, [.. selected]);
            request.Group = new ReportGroup { Kind = ReportGroupKind.Transfers };
            request.IsIncome = isIncome;

            // Act
            var result = await CreateHandler(Now).Get(request, cancellationToken);

            // Assert
            AssertPeriod(
                Assert.Single(result.Value!), new DateOnly(2026, 4, 1), expectedIncome, expectedExpense);
        }

        [Fact]
        public async Task Get_WithAnAccountThatDoesNotExist_ReturnsError()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await AddAccount("Evolución cuenta que existe", cancellationToken);
            var request = CreateRequest(ReportGrouping.Month, account);
            request.AccountIds.Add(999_999);

            // Act
            var result = await CreateHandler(Now).Get(request, cancellationToken);

            // Assert
            AssertAccountsError(result, "Alguna de las cuentas elegidas no existe.");
        }

        [Fact]
        public async Task Get_WithAccountsOfDifferentCurrency_ReturnsError()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var pesos = await AddAccount("Evolución pesos", cancellationToken);
            var dollars = new Account(
                "Evolución dólares", new Icon("wallet", "#FFFFFF"), "USD",
                initialBalance: 0, includeInBalanceGlobal: true, isPrincipal: false);
            _fixture.SmartPocketContext.AddEntity(dollars);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            // Act
            var result = await CreateHandler(Now).Get(
                CreateRequest(ReportGrouping.Month, pesos, dollars), cancellationToken);

            // Assert
            AssertAccountsError(result, "Las cuentas elegidas tienen que ser de la misma moneda.");
        }

        private ReportEvolutionQueryHandler CreateHandler(DateTimeOffset now)
        {
            var context = _fixture.SmartPocketContext;

            return new ReportEvolutionQueryHandler(
                context, new ReportEvolutionRequestValidator(context), TestUserClock.At(now));
        }

        private static ReportEvolutionRequest CreateRequest(ReportGrouping grouping, params Account[] accounts)
        {
            return new ReportEvolutionRequest
            {
                AccountIds = accounts.Select(x => x.Id).ToList(),
                Grouping = grouping,
            };
        }

        private Task<Account> AddAccount(string name, CancellationToken cancellationToken) =>
            RecurringTestData.AddAccount(_fixture, name, cancellationToken);

        /// <summary>
        /// Cada transacción va en una categoría nueva, que es la que devuelve.
        /// </summary>
        private Task<Category> AddExpense(
            Account account, decimal amount, DateOnly effectiveDate, CancellationToken cancellationToken) =>
            AddManual(account, amount, effectiveDate, isIncome: false, cancellationToken);

        private Task<Category> AddIncome(
            Account account, decimal amount, DateOnly effectiveDate, CancellationToken cancellationToken) =>
            AddManual(account, amount, effectiveDate, isIncome: true, cancellationToken);

        private async Task<Category> AddManual(
            Account account,
            decimal amount,
            DateOnly effectiveDate,
            bool isIncome,
            CancellationToken cancellationToken)
        {
            var context = _fixture.SmartPocketContext;

            var category = new Category(
                $"{account.Name} {effectiveDate:yyyy-MM-dd} {isIncome}", new Icon("cart", "#FFFFFF"), isIncome);
            context.AddEntity(category);
            await context.SaveChangesAsync(cancellationToken);

            context.AddEntity(Transaction.CreateAsManualEntry(
                account.Id, category.Id, amount, effectiveDate, isIncome, "Compra"));
            await context.SaveChangesAsync(cancellationToken);
            return category;
        }

        /// <summary>
        /// Mediodía UTC: es el mismo día para el usuario.
        /// </summary>
        private static DateTimeOffset NoonOf(DateOnly date) => new(date, new TimeOnly(12, 0), TimeSpan.Zero);

        private static void AssertPeriod(
            ReportEvolutionPeriodDTO period, DateOnly periodStart, decimal income, decimal expense)
        {
            Assert.Equal(periodStart, period.PeriodStart);
            Assert.Equal(income, period.Income);
            Assert.Equal(expense, period.Expense);
        }

        private static void AssertAccountsError(
            ResultWithErrors<List<ReportEvolutionPeriodDTO>> result, string expectedMessage)
        {
            Assert.True(result.IsFailure);
            var error = Assert.Single(result.Error!);
            Assert.Equal(nameof(ReportEvolutionRequest.AccountIds), error.PropertyName);
            Assert.Equal(expectedMessage, error.Message);
        }
    }
}
