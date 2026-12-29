using FluentValidation.TestHelper;
using SmartPocket.Features.Reports.GroupTransactions;
using SmartPocket.Features.Reports.Shared;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.Reports.GroupTransactions
{
    public class ReportGroupTransactionsRequestValidatorTests
    {
        private const int AccountId = 1;

        [Fact]
        public async Task Validate_WithAValidRequest_ReturnsNoErrors()
        {
            // Arrange
            var request = CreateRequest();

            // Act
            var result = await Validate(request);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public async Task Validate_WithoutAccounts_ReturnsErrorForAccountIds()
        {
            // Arrange
            var request = CreateRequest();
            request.AccountIds = [];

            // Act
            var result = await Validate(request);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.AccountIds)
                .WithErrorMessage("Elegí al menos una cuenta.")
                .Only();
        }

        [Fact]
        public async Task Validate_WithoutPeriod_ReturnsErrorForPeriodStart()
        {
            // Arrange
            var request = CreateRequest();
            request.PeriodStart = default;

            // Act
            var result = await Validate(request);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.PeriodStart)
                .WithErrorMessage("Elegí un período.")
                .Only();
        }

        [Fact]
        public async Task Validate_WithoutGroup_ReturnsErrorForGroup()
        {
            // Arrange
            var request = CreateRequest();
            request.Group = null;

            // Act
            var result = await Validate(request);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Group)
                .WithErrorMessage("Elegí un grupo del desglose.")
                .Only();
        }

        [Fact]
        public async Task Validate_WithACategoryGroupWithoutItsId_ReturnsErrorForCategoryId()
        {
            // Arrange
            var request = CreateRequest();
            request.Group = new ReportGroup { Kind = ReportGroupKind.Category };

            // Act
            var result = await Validate(request);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Group!.CategoryId)
                .WithErrorMessage("Elegí una categoría.")
                .Only();
        }

        private static Task<TestValidationResult<ReportGroupTransactionsRequest>> Validate(ReportGroupTransactionsRequest request)
        {
            var context = new FakeSmartPocketContext().With(AccountTestData.Create(id: AccountId));
            var validator = new ReportGroupTransactionsRequestValidator(context);

            return validator.TestValidateAsync(
                request, cancellationToken: TestContext.Current.CancellationToken);
        }

        /// <summary>
        /// Un pedido válido: cada test cambia solo lo que prueba.
        /// </summary>
        private static ReportGroupTransactionsRequest CreateRequest()
        {
            return new ReportGroupTransactionsRequest
            {
                AccountIds = [AccountId],
                Grouping = ReportGrouping.Month,
                PeriodStart = new DateOnly(2026, 4, 1),
                Group = new ReportGroup { Kind = ReportGroupKind.Transfers },
            };
        }
    }
}
