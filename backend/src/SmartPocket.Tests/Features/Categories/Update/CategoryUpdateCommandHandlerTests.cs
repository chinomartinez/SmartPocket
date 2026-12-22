using NSubstitute;
using SmartPocket.Domain;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Categories.Update;
using SmartPocket.Features.Categories.Usage;
using SmartPocket.Features.Shared.Icons;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.Categories.Update
{
    public class CategoryUpdateCommandHandlerTests
    {
        [Fact]
        public async Task Update_WhenTypeChangesAndCategoryIsInUse_ReturnsErrorForIsIncome()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var category = CreateCategory(id: 5, name: "Freelance", isIncome: true);
            var usage = UsageReturning(category.Id, new CategoryUsageDTO { TransactionCount = 1 });
            var handler = CreateHandler(category, usage);

            // Act
            var result = await handler.Update(UpdateCommand(category.Id, "Freelance", isIncome: false), cancellationToken);

            // Assert
            var error = Assert.Single(result);
            Assert.Equal(nameof(CategoryUpdateCommand.IsIncome), error.PropertyName);
            Assert.Equal("La categoría \"Freelance\" está en uso y no se le puede cambiar el tipo.", error.Message);
            Assert.True(category.IsIncome);
        }

        [Fact]
        public async Task Update_WhenTypeChangesAndCategoryIsNotInUse_ChangesType()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var category = CreateCategory(id: 5, name: "Freelance", isIncome: true);
            var usage = UsageReturning(category.Id, new CategoryUsageDTO());
            var handler = CreateHandler(category, usage);

            // Act
            var result = await handler.Update(UpdateCommand(category.Id, "Freelance", isIncome: false), cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);
            Assert.False(category.IsIncome);
        }

        [Fact]
        public async Task Update_WhenTypeDoesNotChange_UpdatesWithoutCheckingUsage()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: está en uso, pero solo cambia el nombre
            var category = CreateCategory(id: 5, name: "Freelance", isIncome: true);
            var usage = UsageReturning(category.Id, new CategoryUsageDTO { TransactionCount = 1 });
            var handler = CreateHandler(category, usage);

            // Act
            var result = await handler.Update(UpdateCommand(category.Id, "Trabajos", isIncome: true), cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);
            Assert.Equal("Trabajos", category.Name);
            await usage.DidNotReceiveWithAnyArgs().TryGet(default, default);
        }

        [Fact]
        public async Task Update_WhenCategoryIsDefault_ReturnsErrorWithoutChanges()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var category = CreateCategory(id: 5, name: "Otros", isIncome: false, isDefault: true);
            var usage = UsageReturning(category.Id, new CategoryUsageDTO());
            var handler = CreateHandler(category, usage);

            // Act
            var result = await handler.Update(UpdateCommand(category.Id, "Varios", isIncome: false), cancellationToken);

            // Assert
            var error = Assert.Single(result);
            Assert.Equal("La categoría \"Otros\" es del sistema y no se puede editar.", error.Message);
            Assert.Equal("Otros", category.Name);
        }

        private static CategoryUpdateCommandHandler CreateHandler(Category category, ICategoryUsageQueryHandler usage)
        {
            var context = new FakeSmartPocketContext().With(category);
            return new CategoryUpdateCommandHandler(context, new CategoryUpdateValidator(context), usage);
        }

        private static ICategoryUsageQueryHandler UsageReturning(int categoryId, CategoryUsageDTO dto)
        {
            var usage = Substitute.For<ICategoryUsageQueryHandler>();
            usage.TryGet(categoryId, Arg.Any<CancellationToken>()).Returns(dto);
            return usage;
        }

        private static CategoryUpdateCommand UpdateCommand(int id, string name, bool isIncome)
        {
            return new CategoryUpdateCommand
            {
                Id = id,
                Name = name,
                IsIncome = isIncome,
                Icon = new IconDTO { Code = "work", ColorHex = "#FFFFFF" },
            };
        }

        private static Category CreateCategory(int id, string name, bool isIncome, bool isDefault = false)
        {
            return new Category(name, new Icon("work", "#FFFFFF"), isIncome)
            {
                Id = id,
                IsDefault = isDefault,
            };
        }
    }
}
