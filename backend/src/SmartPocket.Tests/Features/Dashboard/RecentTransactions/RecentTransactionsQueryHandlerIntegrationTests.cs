using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Dashboard.RecentTransactions;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.Dashboard.RecentTransactions
{
    [IntegrationTest]
    public class RecentTransactionsQueryHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private readonly RecentTransactionsQueryHandler _handler;
        private readonly IntegrationTestFixture _fixture;

        public RecentTransactionsQueryHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
            _handler = fixture.GetHandler<RecentTransactionsQueryHandler>();
        }

        [Fact]
        public async Task Get_WithEveryOrigin_ReturnsTheShownOnesWithTheirOwner()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(_fixture, "Recientes", cancellationToken);

            // Act
            var result = await _handler.Get(new RecentTransactionsRequest(Count: 10, scenario.Account.Id), cancellationToken);

            // Assert
            Assert.Equal(
                [scenario.ManualExpense.Id, scenario.ManualIncome.Id, scenario.PreviousMonthManualExpense.Id],
                result.Where(x => x.Origin == TransactionSourceType.ManualEntry && x.Occurrence is null && x.Transfer is null && x.StatementPayment is null)
                    .Select(x => x.Id).Order().ToArray());
            Assert.Equal(
                [
                    (scenario.Occurrence.TransactionId, scenario.Occurrence.Rule.Id, scenario.Occurrence.DueDate),
                    (scenario.PreviousMonthOccurrence.TransactionId, scenario.PreviousMonthOccurrence.Rule.Id, scenario.PreviousMonthOccurrence.DueDate),
                ],
                result.Where(x => x.Origin == TransactionSourceType.RecurringTransaction)
                    .Select(x => (x.Id, x.Occurrence!.RecurringTransactionId, x.Occurrence.DueDate)));

            var transfer = Assert.Single(result, x => x.Origin == TransactionSourceType.Transfer);
            Assert.Equal(scenario.Transfer.OriginTransactionId, transfer.Id);
            Assert.Equal(scenario.Transfer.Id, transfer.Transfer?.Id);
            Assert.Equal(scenario.OtherAccount.Id, transfer.Transfer?.OtherAccount.Id);
            Assert.False(transfer.IsIncome);

            var statementPayment = Assert.Single(result, x => x.Origin == TransactionSourceType.CreditCardStatementPayment);
            Assert.Equal(scenario.PaidStatement.TransactionId, statementPayment.Id);
            Assert.Equal(scenario.PaidStatement.CreditCard.Id, statementPayment.StatementPayment?.CreditCardId);
            Assert.Equal(scenario.PaidStatement.Statement.Id, statementPayment.StatementPayment?.StatementId);
            Assert.False(statementPayment.IsIncome);

            // El ajuste de sistema no está
            Assert.Equal(7, result.Count);
            TransactionSourceType[] withCategory = [TransactionSourceType.ManualEntry, TransactionSourceType.RecurringTransaction];
            Assert.All(result, row => Assert.Equal(withCategory.Contains(row.Origin), row.Category is not null));
        }

        [Fact]
        public async Task Get_WhenTheRuleWasDeletedKeepingItsPayments_ReturnsThePaymentAsManualWithoutOwner()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: se elimina la regla del pago de este mes
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(_fixture, "Recientes regla eliminada", cancellationToken);
            await OccurrenceTestData.DeleteRule(_fixture, scenario.Occurrence.Rule, cancellationToken);

            // Act
            var result = await _handler.Get(new RecentTransactionsRequest(Count: 10, scenario.Account.Id), cancellationToken);

            // Assert: es una manual más, sin dueño
            var row = result.Single(x => x.Id == scenario.Occurrence.TransactionId);
            Assert.Equal(TransactionSourceType.ManualEntry, row.Origin);
            Assert.Equal(scenario.ExpenseCategory.Id, row.Category?.Id);
            Assert.Null(row.Occurrence);
        }

        [Fact]
        public async Task Get_WithTransferDestination_ReturnsTheTransferAsIncomeWithTheOriginAccount()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(_fixture, "Recientes destino", cancellationToken);

            // Act
            var result = await _handler.Get(new RecentTransactionsRequest(Count: 10, scenario.OtherAccount.Id), cancellationToken);

            // Assert
            var row = Assert.Single(result);
            Assert.Equal(scenario.Transfer.DestinationTransactionId, row.Id);
            Assert.True(row.IsIncome);
            Assert.Equal(scenario.Transfer.Id, row.Transfer?.Id);
            Assert.Equal(scenario.Account.Id, row.Transfer?.OtherAccount.Id);
        }
    }
}
