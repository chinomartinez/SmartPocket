using FluentValidation;
using SmartPocket.Features.RecurringTransactions.Create;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.RecurringTransactions.Create
{
    public class RecurringTransactionCreateCommandHandlerTests
    {
        [Fact]
        public async Task Create_WhenValidationFails_ReturnsErrorsWithoutPersisting()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var context = new FakeSmartPocketContext();

            var validator = new InlineValidator<RecurringTransactionCreateCommand>();
            validator.RuleFor(x => x.Description).Must(_ => false).WithMessage("Descripción inválida");

            var handler = new RecurringTransactionCreateCommandHandler(context, validator);

            // Act
            var result = await handler.Create(CreateCommand(), cancellationToken);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Contains(result.Error, error => error.Message == "Descripción inválida");
            Assert.Empty(context.Saved<RecurringTransaction>());
        }

        [Fact]
        public async Task Create_WithValidCommand_PersistsMonthlyRuleFromFirstDueDate()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var context = new FakeSmartPocketContext();
            var handler = new RecurringTransactionCreateCommandHandler(
                context,
                new InlineValidator<RecurringTransactionCreateCommand>());

            var command = CreateCommand(firstDueDate: new DateOnly(2026, 12, 16));

            // Act
            var result = await handler.Create(command, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);

            var recurring = Assert.Single(context.Saved<RecurringTransaction>());
            Assert.Equal(command.AccountId, recurring.AccountId);
            Assert.Equal(command.CategoryId, recurring.CategoryId);
            Assert.Equal(command.IsIncome, recurring.IsIncome);
            Assert.Equal(command.Description, recurring.Description);
            Assert.Equal(command.PlannedAmount, recurring.PlannedAmount);
            Assert.Equal(new DateOnly(2026, 12, 16), recurring.FirstDueDate);
            Assert.Equal(16, recurring.DayOfMonth);
            Assert.Equal(recurring.Id, result.Value.Id);
        }

        private static RecurringTransactionCreateCommand CreateCommand(
            DateOnly? firstDueDate = null)
        {
            return new RecurringTransactionCreateCommand
            {
                AccountId = 1,
                CategoryId = 2,
                IsIncome = false,
                Description = "Alquiler",
                PlannedAmount = 150000,
                FirstDueDate = firstDueDate ?? new DateOnly(2026, 12, 16),
            };
        }
    }
}
