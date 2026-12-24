using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Transactions;
using SmartPocket.Domain.Transfers;
using SmartPocket.Features.Transfers.Delete;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.Transfers.Delete
{
    [IntegrationTest]
    public class TransferDeleteCommandHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private readonly IntegrationTestFixture _fixture;

        public TransferDeleteCommandHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task Delete_WithExistingTransfer_SoftDeletesTheTransferAndItsTwoTransactions()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: sin nada en el contexto, como en un request nuevo. Si quedara la transferencia
            // recién creada, sus transacciones ya estarían cargadas.
            var context = _fixture.SmartPocketContext;
            var origin = await RecurringTestData.AddAccount(_fixture, "Caja", cancellationToken);
            var destination = await RecurringTestData.AddAccount(_fixture, "Broker", cancellationToken);
            var transfer = new Transfer(origin.Id, destination.Id, 600_000, new DateOnly(2026, 12, 20));
            context.AddEntity(transfer);
            await context.SaveChangesAsync(cancellationToken);
            context.DiscardAllChanges();

            var handler = _fixture.GetHandler<TransferDeleteCommandHandler>();

            // Act
            var result = await handler.Delete(transfer.Id, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);
            context.DiscardAllChanges();

            var savedTransfer = await context.Query<Transfer>().IgnoreQueryFilters()
                .SingleAsync(x => x.Id == transfer.Id, cancellationToken);
            Assert.True(savedTransfer.IsDeleted);

            var savedTransactions = await context.Query<Transaction>().IgnoreQueryFilters()
                .Where(x => x.AccountId == origin.Id || x.AccountId == destination.Id)
                .ToListAsync(cancellationToken);
            Assert.Equal(2, savedTransactions.Count);
            Assert.All(savedTransactions, x => Assert.True(x.IsDeleted));
        }
    }
}
