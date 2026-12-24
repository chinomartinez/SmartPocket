using SmartPocket.Features.Dashboard.MonthlyBalance;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.Dashboard.MonthlyBalances
{
    [IntegrationTest]
    public class MonthlyBalancesQueryHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private readonly MonthlyBalancesQueryHandler _handler;
        private readonly IntegrationTestFixture _fixture;

        public MonthlyBalancesQueryHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
            _handler = fixture.GetHandler<MonthlyBalancesQueryHandler>();
        }

        [Fact]
        public async Task Get_WithEveryOrigin_AddsTheShownOnesInTheMonthAndThePreviousOne()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(_fixture, "Mes", cancellationToken);

            // Act
            var result = await _handler.Get(scenario.Account.Id, cancellationToken);

            // Assert
            Assert.Equal(TransactionOriginsTestData.ManualIncomeAmount, result.Income.Amount);
            Assert.Equal(
                TransactionOriginsTestData.ManualExpenseAmount
                    + TransactionOriginsTestData.OccurrenceAmount
                    + TransactionOriginsTestData.TransferAmount
                    + TransactionOriginsTestData.StatementPaymentAmount,
                result.Expense.Amount);
            Assert.Equal(0, result.Income.PreviousAmount);
            Assert.Equal(
                TransactionOriginsTestData.PreviousMonthManualExpenseAmount
                    + TransactionOriginsTestData.PreviousMonthOccurrenceAmount,
                result.Expense.PreviousAmount);
        }

        [Fact]
        public async Task Get_WhenTheRuleWasDeletedKeepingItsPayments_StillAddsThePayment()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: se elimina la regla del pago de este mes
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(_fixture, "Mes regla eliminada", cancellationToken);
            await OccurrenceTestData.DeleteRule(_fixture, scenario.Occurrence.Rule, cancellationToken);

            // Act
            var result = await _handler.Get(scenario.Account.Id, cancellationToken);

            // Assert
            Assert.Equal(
                TransactionOriginsTestData.ManualExpenseAmount
                    + TransactionOriginsTestData.OccurrenceAmount
                    + TransactionOriginsTestData.TransferAmount
                    + TransactionOriginsTestData.StatementPaymentAmount,
                result.Expense.Amount);
        }

        [Fact]
        public async Task Get_WithTransferDestination_AddsTheTransferAsIncome()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(_fixture, "Mes destino", cancellationToken);

            // Act
            var result = await _handler.Get(scenario.OtherAccount.Id, cancellationToken);

            // Assert
            Assert.Equal(TransactionOriginsTestData.TransferAmount, result.Income.Amount);
            Assert.Equal(0, result.Expense.Amount);
        }
    }
}
