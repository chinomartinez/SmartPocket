using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Accounts.Delete;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.Accounts.Delete
{
    [IntegrationTest]
    public class AccountDeleteCommandHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private readonly IntegrationTestFixture _fixture;

        public AccountDeleteCommandHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task SoftDelete_WithOnlyInitialBalance_SoftDeletesAccountAndAdjustment()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var context = _fixture.SmartPocketContext;
            var account = await RecurringTestData.AddAccount(_fixture, "Creada por error", cancellationToken);
            var adjustment = Transaction.CreateAsSystemAdjustment(account.Id, 1000, "Initial balance");
            context.AddEntity(adjustment);
            await context.SaveChangesAsync(cancellationToken);
            context.DiscardAllChanges();

            var handler = _fixture.GetHandler<AccountDeleteCommandHandler>();

            // Act
            var result = await handler.SoftDelete(account.Id, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);

            var savedAccount = await context.Query<Account>().IgnoreQueryFilters()
                .SingleAsync(x => x.Id == account.Id, cancellationToken);
            Assert.True(savedAccount.IsDeleted);

            var savedAdjustment = await context.Query<Transaction>().IgnoreQueryFilters()
                .SingleAsync(x => x.Id == adjustment.Id, cancellationToken);
            Assert.True(savedAdjustment.IsDeleted);
        }

        [Fact]
        public async Task SoftDelete_WhenAccountIsInUse_KeepsAccount()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var context = _fixture.SmartPocketContext;
            var account = await RecurringTestData.AddAccount(_fixture, "En uso", cancellationToken);
            var category = await RecurringTestData.AddCategory(_fixture, "Categoría de la cuenta en uso", cancellationToken);
            context.AddEntity(Transaction.CreateAsManualEntry(account.Id, category.Id, 100, new DateOnly(2026, 12, 1), false, "Supermercado"));
            await context.SaveChangesAsync(cancellationToken);
            context.DiscardAllChanges();

            var handler = _fixture.GetHandler<AccountDeleteCommandHandler>();

            // Act
            var result = await handler.SoftDelete(account.Id, cancellationToken);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.True(await context.Query<Account>().AnyAsync(x => x.Id == account.Id, cancellationToken));
        }
    }
}
