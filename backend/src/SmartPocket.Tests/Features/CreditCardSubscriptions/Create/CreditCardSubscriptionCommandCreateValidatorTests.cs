using FluentValidation.TestHelper;
using SmartPocket.Domain;
using SmartPocket.Domain.CreditCards;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.CreditCardSubscriptions.Create;
using SmartPocket.Features.Transactions;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.CreditCardSubscriptions.Create
{
    public class CreditCardSubscriptionCommandCreateValidatorTests
    {
        private const int CreditCardId = 1;
        private const int ExpenseCategoryId = 10;
        private const int IncomeCategoryId = 20;

        [Fact]
        public async Task Validate_WithExpenseCategory_ReturnsNoErrorForCategoryId()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Act
            var result = await CreateValidator().TestValidateAsync(CreateCommand(ExpenseCategoryId), cancellationToken: cancellationToken);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.CategoryId);
        }

        [Fact]
        public async Task Validate_WithIncomeCategory_ReturnsErrorForCategoryId()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Act
            var result = await CreateValidator().TestValidateAsync(CreateCommand(IncomeCategoryId), cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.CategoryId).WithErrorMessage("La categoría debe ser de gasto.");
        }

        private static CreditCardSubscriptionCommandCreateValidator CreateValidator()
        {
            var context = new FakeSmartPocketContext()
                .With(new CreditCard("Visa", new Icon("card", "#FFFFFF"), "ARS", 100000,
                    new DayRange(20, 25), new DayRange(1, 5)) { Id = CreditCardId })
                .With(
                    new Category("Comida", new Icon("food", "#FFFFFF"), isIncome: false) { Id = ExpenseCategoryId },
                    new Category("Sueldo", new Icon("work", "#FFFFFF"), isIncome: true) { Id = IncomeCategoryId });

            return new CreditCardSubscriptionCommandCreateValidator(context);
        }

        private static CreditCardSubscriptionCreateCommand CreateCommand(int categoryId)
        {
            return new CreditCardSubscriptionCreateCommand
            {
                CreditCardId = CreditCardId,
                CategoryId = categoryId,
                Description = "Streaming",
                EffectiveDate = new DateOnly(2026, 12, 1),
                SubscriptionAmount = new MoneyDTO { Amount = 5000, CurrencyCode = "ARS" },
            };
        }
    }
}
