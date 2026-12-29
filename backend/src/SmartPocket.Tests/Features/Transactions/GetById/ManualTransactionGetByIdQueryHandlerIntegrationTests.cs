using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Transactions.GetById;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.Transactions.GetById
{
    [IntegrationTest]
    public class ManualTransactionGetByIdQueryHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private readonly IntegrationTestFixture _fixture;
        private readonly ManualTransactionGetByIdQueryHandler _handler;

        public ManualTransactionGetByIdQueryHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
            _handler = fixture.GetHandler<ManualTransactionGetByIdQueryHandler>();
        }

        [Fact]
        public async Task GetById_WhenTheTransactionIsManual_ReturnsItsData()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(
                _fixture, "Obtener manual", cancellationToken);

            // Act
            var result = await _handler.GetById(scenario.ManualExpense.Id, cancellationToken);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(scenario.ManualExpense.Id, result.Id);
            Assert.Equal(scenario.Account.Id, result.AccountId);
            Assert.Equal(scenario.ExpenseCategory.Id, result.CategoryId);
            Assert.Equal(TransactionOriginsTestData.ManualExpenseAmount, result.AccountMoney.Amount);
            Assert.Equal(scenario.Today, result.EffectiveDate);
            Assert.Equal("Supermercado", result.Description);
            Assert.False(result.IsIncome);
        }

        [Theory]
        [InlineData(TransactionSourceType.RecurringTransaction)]
        [InlineData(TransactionSourceType.Transfer)]
        [InlineData(TransactionSourceType.CreditCardStatementPayment)]
        [InlineData(TransactionSourceType.SystemAdjustment)]
        public async Task GetById_WhenTheTransactionIsNotManual_ReturnsNull(TransactionSourceType origin)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var scenario = await TransactionOriginsTestData.AddOneOfEachOrigin(
                _fixture, $"Obtener {origin}", cancellationToken);
            var transactionId = origin switch
            {
                TransactionSourceType.RecurringTransaction => scenario.Occurrence.TransactionId,
                TransactionSourceType.Transfer => scenario.Transfer.OriginTransactionId,
                TransactionSourceType.CreditCardStatementPayment => scenario.PaidStatement.TransactionId,
                TransactionSourceType.SystemAdjustment => scenario.SystemAdjustment.Id,
                _ => throw new ArgumentOutOfRangeException(nameof(origin), origin, null),
            };

            // Act
            var result = await _handler.GetById(transactionId, cancellationToken);

            // Assert: el controller responde 404 con null
            Assert.Null(result);
        }
    }
}
