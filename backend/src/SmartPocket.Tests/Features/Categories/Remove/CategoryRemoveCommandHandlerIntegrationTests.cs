using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Categories.Remove;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.Categories.Remove
{
    [IntegrationTest]
    public class CategoryRemoveCommandHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private readonly IntegrationTestFixture _fixture;

        public CategoryRemoveCommandHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task Remove_WhenCategoryIsNotInUse_SoftDeletesCategory()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var context = _fixture.SmartPocketContext;
            var category = await RecurringTestData.AddCategory(_fixture, "Sin uso", cancellationToken);
            context.DiscardAllChanges();

            var handler = _fixture.GetHandler<CategoryRemoveCommandHandler>();

            // Act
            var result = await handler.Remove(category.Id, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);

            var saved = await context.Query<Category>().IgnoreQueryFilters()
                .SingleAsync(x => x.Id == category.Id, cancellationToken);
            Assert.True(saved.IsDeleted);
        }

        [Fact]
        public async Task Remove_WhenCategoryIsInUse_KeepsCategory()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var context = _fixture.SmartPocketContext;
            var account = await RecurringTestData.AddAccount(_fixture, "Cuenta de la categoría en uso", cancellationToken);
            var category = await RecurringTestData.AddCategory(_fixture, "En uso", cancellationToken);
            context.AddEntity(Transaction.CreateAsManualEntry(account.Id, category.Id, 100, new DateOnly(2026, 12, 1), false, "Supermercado"));
            await context.SaveChangesAsync(cancellationToken);
            context.DiscardAllChanges();

            var handler = _fixture.GetHandler<CategoryRemoveCommandHandler>();

            // Act
            var result = await handler.Remove(category.Id, cancellationToken);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.True(await context.Query<Category>().AnyAsync(x => x.Id == category.Id, cancellationToken));
        }
    }
}
