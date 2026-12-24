using FluentValidation.TestHelper;
using SmartPocket.Domain;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Transactions.Update;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.Transactions.Update
{
    public class ManualTransactionUpdateCommandValidatorTests
    {
        private const int AccountId = 1;
        private const int ExpenseCategoryId = 10;
        private const int IncomeCategoryId = 20;

        [Theory]
        [InlineData(false, ExpenseCategoryId)]
        [InlineData(true, IncomeCategoryId)]
        public async Task Validate_WhenCategoryMatchesType_ReturnsNoErrorForCategoryId(bool isIncome, int categoryId)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Act
            var result = await CreateValidator().TestValidateAsync(
                CreateCommand(isIncome, categoryId),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.CategoryId);
        }

        [Theory]
        [InlineData(false, IncomeCategoryId, "La categoría debe ser de gasto.")]
        [InlineData(true, ExpenseCategoryId, "La categoría debe ser de ingreso.")]
        public async Task Validate_WhenCategoryIsOfTheOtherType_ReturnsErrorForCategoryId(bool isIncome, int categoryId, string message)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Act
            var result = await CreateValidator().TestValidateAsync(
                CreateCommand(isIncome, categoryId),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.CategoryId).WithErrorMessage(message);
        }

        private static ManualTransactionUpdateCommandValidator CreateValidator()
        {
            var context = new FakeSmartPocketContext()
                .With(AccountTestData.Create(id: AccountId))
                .With(
                    new Category("Comida", new Icon("food", "#FFFFFF"), isIncome: false) { Id = ExpenseCategoryId },
                    new Category("Sueldo", new Icon("work", "#FFFFFF"), isIncome: true) { Id = IncomeCategoryId });

            return new ManualTransactionUpdateCommandValidator(context);
        }

        private static ManualTransactionUpdateCommand CreateCommand(bool isIncome, int categoryId)
        {
            return new ManualTransactionUpdateCommand
            {
                Id = 1,
                AccountId = AccountId,
                CategoryId = categoryId,
                Amount = 100,
                EffectiveDate = new DateOnly(2026, 12, 1),
                IsIncome = isIncome,
            };
        }
    }
}
