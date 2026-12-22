using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Categories.Update;
using SmartPocket.Features.Shared.Icons;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.Categories.Update
{
    [IntegrationTest]
    public class CategoryUpdateCommandHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private readonly IntegrationTestFixture _fixture;

        public CategoryUpdateCommandHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task Update_WhenCategoryIsNotInUse_ChangesType()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: la categoría de prueba es de gasto
            var context = _fixture.SmartPocketContext;
            var category = await RecurringTestData.AddCategory(_fixture, "Cambia de tipo sin uso", cancellationToken);
            context.DiscardAllChanges();

            var handler = _fixture.GetHandler<CategoryUpdateCommandHandler>();

            // Act
            var result = await handler.Update(UpdateCommand(category.Id, category.Name, isIncome: true), cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);
            Assert.True(await GetIsIncome(category.Id, cancellationToken));
        }

        [Fact]
        public async Task Update_WhenCategoryIsInUse_KeepsType()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var context = _fixture.SmartPocketContext;
            var account = await RecurringTestData.AddAccount(_fixture, "Cuenta de la categoría que cambia de tipo", cancellationToken);
            var category = await RecurringTestData.AddCategory(_fixture, "Cambia de tipo en uso", cancellationToken);
            context.AddEntity(Transaction.CreateAsManualEntry(account.Id, category.Id, 100, new DateOnly(2026, 12, 1), false, "Supermercado"));
            await context.SaveChangesAsync(cancellationToken);
            context.DiscardAllChanges();

            var handler = _fixture.GetHandler<CategoryUpdateCommandHandler>();

            // Act
            var result = await handler.Update(UpdateCommand(category.Id, category.Name, isIncome: true), cancellationToken);

            // Assert
            Assert.Single(result);
            Assert.False(await GetIsIncome(category.Id, cancellationToken));
        }

        private async Task<bool> GetIsIncome(int categoryId, CancellationToken cancellationToken)
        {
            _fixture.SmartPocketContext.DiscardAllChanges();

            return await _fixture.SmartPocketContext.Query<Category>()
                .Where(x => x.Id == categoryId)
                .Select(x => x.IsIncome)
                .SingleAsync(cancellationToken);
        }

        private static CategoryUpdateCommand UpdateCommand(int id, string name, bool isIncome)
        {
            return new CategoryUpdateCommand
            {
                Id = id,
                Name = name,
                IsIncome = isIncome,
                Icon = new IconDTO { Code = "home", ColorHex = "#FFFFFF" },
            };
        }
    }
}
