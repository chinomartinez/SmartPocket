using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Dashboard.MonthlyBalance;
using SmartPocket.Features.Transactions.List;
using SmartPocket.Features.Transactions.Shared;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.Transactions.List
{
    [IntegrationTest]
    public class TransactionListQueryHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private readonly TransactionListQueryHandler _handler;
        private readonly MonthlyBalancesQueryHandler _monthlyBalancesHandler;
        private readonly IntegrationTestFixture _fixture;

        public TransactionListQueryHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
            _handler = fixture.GetHandler<TransactionListQueryHandler>();
            _monthlyBalancesHandler = fixture.GetHandler<MonthlyBalancesQueryHandler>();
        }

        [Fact]
        public async Task Get_WithExpensesOfTheMonth_ReturnsTheShownOnesWithTheirOwner()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(_fixture, "Lista gastos", cancellationToken);

            // Act
            var result = await _handler.Get(MonthRequest(scenario, scenario.Account.Id, isIncome: false), cancellationToken);

            // Assert
            Assert.Equal(4, result.Count);

            var manual = result.Single(x => x.Id == scenario.ManualExpense.Id);
            Assert.Equal(TransactionSourceType.ManualEntry, manual.Origin);
            Assert.Equal(scenario.ExpenseCategory.Id, manual.Category?.Id);
            Assert.Equal(TransactionOriginsTestData.ManualExpenseAmount, manual.Money.Amount);
            Assert.Null(manual.Occurrence);
            Assert.Null(manual.Transfer);
            Assert.Null(manual.StatementPayment);

            var occurrence = result.Single(x => x.Id == scenario.Occurrence.TransactionId);
            Assert.Equal(TransactionSourceType.RecurringTransaction, occurrence.Origin);
            Assert.Equal(scenario.ExpenseCategory.Id, occurrence.Category?.Id);
            Assert.Equal(TransactionOriginsTestData.OccurrenceAmount, occurrence.Money.Amount);
            Assert.Equal(scenario.Occurrence.Rule.Id, occurrence.Occurrence?.RecurringTransactionId);
            Assert.Equal(scenario.Occurrence.DueDate, occurrence.Occurrence?.DueDate);
            Assert.Null(occurrence.Transfer);

            var transfer = result.Single(x => x.Id == scenario.Transfer.OriginTransactionId);
            Assert.Equal(TransactionSourceType.Transfer, transfer.Origin);
            Assert.Null(transfer.Category);
            Assert.Null(transfer.Occurrence);
            Assert.Equal(TransactionOriginsTestData.TransferAmount, transfer.Money.Amount);
            Assert.Equal(scenario.Transfer.Id, transfer.Transfer?.Id);
            AssertAccount(scenario.OtherAccount, transfer.Transfer?.OtherAccount);
            Assert.Null(transfer.StatementPayment);

            var statementPayment = result.Single(x => x.Id == scenario.PaidStatement.TransactionId);
            Assert.Equal(TransactionSourceType.CreditCardStatementPayment, statementPayment.Origin);
            Assert.Null(statementPayment.Category);
            Assert.Null(statementPayment.Occurrence);
            Assert.Null(statementPayment.Transfer);
            Assert.Null(statementPayment.Description);
            Assert.Equal(TransactionOriginsTestData.StatementPaymentAmount, statementPayment.Money.Amount);
            Assert.Equal(scenario.PaidStatement.CreditCard.Id, statementPayment.StatementPayment?.CreditCardId);
            Assert.Equal("Lista gastos Visa", statementPayment.StatementPayment?.CreditCardName);
            Assert.Equal(scenario.PaidStatement.Statement.Id, statementPayment.StatementPayment?.StatementId);
            Assert.Equal("Resumen del mes", statementPayment.StatementPayment?.StatementDescription);
        }

        [Fact]
        public async Task Get_WhenTheRuleWasDeletedKeepingItsPayments_ReturnsThePaymentAsManualWithoutOwner()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: se elimina la regla del pago de este mes
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(_fixture, "Lista regla eliminada", cancellationToken);
            await OccurrenceTestData.DeleteRule(_fixture, scenario.Occurrence.Rule, cancellationToken);

            // Act
            var result = await _handler.Get(MonthRequest(scenario, scenario.Account.Id, isIncome: false), cancellationToken);

            // Assert: es una manual más, sin dueño
            var row = result.Single(x => x.Id == scenario.Occurrence.TransactionId);
            Assert.Equal(TransactionSourceType.ManualEntry, row.Origin);
            Assert.Equal(scenario.ExpenseCategory.Id, row.Category?.Id);
            Assert.Null(row.Occurrence);
        }

        [Fact]
        public async Task Get_WithIncomesOfTheMonth_ReturnsTheManualOneWithoutTheSystemAdjustment()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(_fixture, "Lista ingresos", cancellationToken);

            // Act
            var result = await _handler.Get(MonthRequest(scenario, scenario.Account.Id, isIncome: true), cancellationToken);

            // Assert
            var row = Assert.Single(result);
            Assert.Equal(scenario.ManualIncome.Id, row.Id);
            Assert.Equal(TransactionSourceType.ManualEntry, row.Origin);
        }

        [Fact]
        public async Task Get_WithIncomesOfTheTransferDestination_ReturnsTheTransferWithTheOriginAccount()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(_fixture, "Lista destino", cancellationToken);

            // Act
            var result = await _handler.Get(MonthRequest(scenario, scenario.OtherAccount.Id, isIncome: true), cancellationToken);

            // Assert
            var row = Assert.Single(result);
            Assert.Equal(scenario.Transfer.DestinationTransactionId, row.Id);
            Assert.Equal(TransactionSourceType.Transfer, row.Origin);
            Assert.True(row.IsIncome);
            Assert.Null(row.Category);
            Assert.Equal(TransactionOriginsTestData.TransferAmount, row.Money.Amount);
            Assert.Equal(scenario.Transfer.Id, row.Transfer?.Id);
            AssertAccount(scenario.Account, row.Transfer?.OtherAccount);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public async Task Get_WithTotalOfTheMonth_MatchesTheMonthlyCard(bool isIncome, bool isTransferDestination)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(
                _fixture, $"Lista total {isIncome} {isTransferDestination}", cancellationToken);
            var account = isTransferDestination ? scenario.OtherAccount : scenario.Account;

            // Act
            var rows = await _handler.Get(MonthRequest(scenario, account.Id, isIncome), cancellationToken);
            var monthly = await _monthlyBalancesHandler.Get(account.Id, cancellationToken);

            // Assert
            var cardAmount = isIncome ? monthly.Income.Amount : monthly.Expense.Amount;
            Assert.Equal(cardAmount, rows.Sum(x => x.Money.Amount));
        }

        private static void AssertAccount(Account expected, TransactionRowAccountDTO? actual)
        {
            Assert.NotNull(actual);
            Assert.Equal(expected.Id, actual.Id);
            Assert.Equal(expected.Name, actual.Name);
            Assert.Equal(expected.Icon.Code, actual.Icon.Code);
            Assert.Equal(expected.Icon.ColorHex, actual.Icon.ColorHex);
        }

        private static TransactionListRequest MonthRequest(
            TransactionOriginsTestData.Scenario scenario, int accountId, bool isIncome) => new()
        {
            AccountId = accountId,
            IsIncome = isIncome,
            From = scenario.MonthStart,
            To = scenario.MonthEnd,
        };
    }
}
