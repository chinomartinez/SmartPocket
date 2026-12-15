using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Transactions.Delete;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.Transactions.Delete
{
    [IntegrationTest]
    public class TransactionDeleteCommandHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private readonly IntegrationTestFixture _fixture;
        private readonly TransactionDeleteCommandHandler _handler;

        public TransactionDeleteCommandHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
            _handler = fixture.GetHandler<TransactionDeleteCommandHandler>();
        }

        [Fact]
        public async Task Delete_WhenTheTransactionIsNotManual_IsRejectedAndTheTransactionStays()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await RecurringTestData.AddAccount(_fixture, "Cuenta eliminar bloqueada", cancellationToken);
            var category = await RecurringTestData.AddCategory(_fixture, "Categoría eliminar bloqueada", cancellationToken);
            var (_, transaction) = await RecurringTestData.AddConfirmedOccurrence(
                _fixture, account, category, "Netflix", cancellationToken);

            // Act
            var result = await _handler.Delete(transaction.Id, cancellationToken);

            // Assert
            Assert.Single(result);
            Assert.True(await TransactionExists(transaction.Id, cancellationToken));
        }

        private async Task<bool> TransactionExists(int id, CancellationToken cancellationToken)
        {
            _fixture.SmartPocketContext.DiscardAllChanges();

            return await _fixture.SmartPocketContext.Query<Transaction>()
                .AnyAsync(x => x.Id == id, cancellationToken);
        }
    }
}
