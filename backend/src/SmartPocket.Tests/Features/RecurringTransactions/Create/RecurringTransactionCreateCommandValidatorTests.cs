using FluentValidation.TestHelper;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.Create;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.RecurringTransactions.Create
{
    public class RecurringTransactionCreateCommandValidatorTests
    {
        private static readonly DateTimeOffset Now = new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);

        [Fact]
        public async Task Validate_WithValidCommand_ReturnsNoErrors()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public async Task Validate_WhenAccountDoesNotExist_ReturnsErrorForAccountId()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(accountId: 999),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.AccountId);
        }

        [Fact]
        public async Task Validate_WhenCategoryDoesNotExist_ReturnsErrorForCategoryId()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(categoryId: 999),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.CategoryId);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task Validate_WithNonPositiveAmount_ReturnsErrorForPlannedAmount(decimal amount)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(plannedAmount: amount),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.PlannedAmount);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task Validate_WithEmptyDescription_ReturnsErrorForDescription(string description)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(description: description),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Description);
        }

        [Fact]
        public async Task Validate_WithDefaultFirstDueDate_ReturnsErrorForFirstDueDate()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(firstDueDate: new DateOnly()),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.FirstDueDate);
        }

        [Fact]
        public async Task Validate_WhenFirstDueDateIsOlderThanTwelveMonths_ReturnsErrorForFirstDueDate()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(firstDueDate: new DateOnly(2025, 11, 20)),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.FirstDueDate);
        }

        private static RecurringTransactionCreateCommandValidator CreateValidator()
        {
            var account = AccountTestData.Create(id: 1);
            var category = new Category("Alquiler", new Icon("home", "#FFFFFF"), isIncome: false)
            {
                Id = 2
            };

            var context = new FakeSmartPocketContext()
                .With<Account>(account)
                .With<Category>(category);

            return new RecurringTransactionCreateCommandValidator(
                context,
                new FixedTimeProvider(Now));
        }

        private static RecurringTransactionCreateCommand CreateCommand(
            int accountId = 1,
            int categoryId = 2,
            string description = "Alquiler",
            decimal plannedAmount = 150000,
            DateOnly? firstDueDate = null)
        {
            return new RecurringTransactionCreateCommand
            {
                AccountId = accountId,
                CategoryId = categoryId,
                IsIncome = false,
                Description = description,
                PlannedAmount = plannedAmount,
                FirstDueDate = firstDueDate ?? new DateOnly(2026, 12, 16),
            };
        }
    }
}
