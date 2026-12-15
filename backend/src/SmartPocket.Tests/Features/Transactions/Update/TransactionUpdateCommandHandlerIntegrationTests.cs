using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Transactions.Update;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.Transactions.Update
{
    [IntegrationTest]
    public class TransactionUpdateCommandHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private readonly IntegrationTestFixture _fixture;
        private readonly TransactionUpdateCommandHandler _handler;

        public TransactionUpdateCommandHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
            _handler = fixture.GetHandler<TransactionUpdateCommandHandler>();
        }

        [Fact]
        public async Task Update_WhenTheTransactionIsNotManual_IsRejectedAndNothingChanges()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await RecurringTestData.AddAccount(_fixture, "Cuenta editar bloqueada", cancellationToken);
            var category = await RecurringTestData.AddCategory(_fixture, "Categoría editar bloqueada", cancellationToken);
            var (_, transaction) = await RecurringTestData.AddConfirmedOccurrence(
                _fixture, account, category, "Netflix", cancellationToken);

            var command = UpdateCommand(transaction.Id, account.Id, category.Id);

            // Act
            var result = await _handler.Update(command, cancellationToken);

            // Assert
            Assert.Single(result);
            Assert.Equal(25000, (await GetTransaction(transaction.Id, cancellationToken)).Amount);
        }

        private static TransactionUpdateCommand UpdateCommand(int id, int accountId, int categoryId)
        {
            return new TransactionUpdateCommand
            {
                Id = id,
                AccountId = accountId,
                CategoryId = categoryId,
                Amount = 30000,
                EffectiveDate = RecurringTestData.Today,
                Description = "Cambio desde Transacciones",
                IsIncome = false,
            };
        }

        private async Task<Transaction> GetTransaction(int id, CancellationToken cancellationToken)
        {
            _fixture.SmartPocketContext.DiscardAllChanges();

            return await _fixture.SmartPocketContext.Query<Transaction>()
                .AsNoTracking()
                .SingleAsync(x => x.Id == id, cancellationToken);
        }
    }
}
