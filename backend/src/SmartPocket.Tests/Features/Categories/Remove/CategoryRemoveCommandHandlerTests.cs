using NSubstitute;
using SmartPocket.Domain;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Categories.Remove;
using SmartPocket.Features.Categories.Usage;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.Categories.Remove
{
    public class CategoryRemoveCommandHandlerTests
    {
        [Fact]
        public async Task Remove_WhenCategoryIsInUse_ReturnsErrorWithoutDeleting()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var category = CreateCategory(id: 5, name: "Comida");
            var context = new FakeSmartPocketContext().With(category);
            var usage = Substitute.For<ICategoryUsageQueryHandler>();
            usage.TryGet(category.Id, Arg.Any<CancellationToken>())
                .Returns(new CategoryUsageDTO { CreditCardPurchaseCount = 1 });

            var handler = new CategoryRemoveCommandHandler(context, usage);

            // Act
            var result = await handler.Remove(category.Id, cancellationToken);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal("La categoría \"Comida\" está en uso y no se puede eliminar.", result.Error.Message);
            Assert.Single(context.Saved<Category>());
        }

        [Fact]
        public async Task Remove_WhenCategoryIsDefault_ReturnsErrorWithoutDeleting()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var category = CreateCategory(id: 5, name: "Otros", isDefault: true);
            var context = new FakeSmartPocketContext().With(category);
            var usage = Substitute.For<ICategoryUsageQueryHandler>();
            usage.TryGet(category.Id, Arg.Any<CancellationToken>())
                .Returns(new CategoryUsageDTO());

            var handler = new CategoryRemoveCommandHandler(context, usage);

            // Act
            var result = await handler.Remove(category.Id, cancellationToken);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal("La categoría \"Otros\" es del sistema y no se puede eliminar.", result.Error.Message);
            Assert.Single(context.Saved<Category>());
        }

        [Fact]
        public async Task Remove_WhenCategoryIsNotInUse_DeletesCategory()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var category = CreateCategory(id: 5, name: "Comida");
            var context = new FakeSmartPocketContext().With(category);
            var usage = Substitute.For<ICategoryUsageQueryHandler>();
            usage.TryGet(category.Id, Arg.Any<CancellationToken>())
                .Returns(new CategoryUsageDTO());

            var handler = new CategoryRemoveCommandHandler(context, usage);

            // Act
            var result = await handler.Remove(category.Id, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Empty(context.Saved<Category>());
        }

        private static Category CreateCategory(int id, string name, bool isDefault = false)
        {
            return new Category(name, new Icon("food", "#FFFFFF"), isIncome: false)
            {
                Id = id,
                IsDefault = isDefault,
            };
        }
    }
}
