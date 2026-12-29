using FluentValidation.TestHelper;
using SmartPocket.Features.Reports.Breakdown;
using SmartPocket.Features.Reports.Shared;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.Reports.Breakdown
{
    public class ReportBreakdownRequestValidatorTests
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

        private static Task<TestValidationResult<ReportBreakdownRequest>> Validate(ReportBreakdownRequest request)
        {
            var context = new FakeSmartPocketContext().With(AccountTestData.Create(id: AccountId));
            var validator = new ReportBreakdownRequestValidator(context);

            return validator.TestValidateAsync(
                request, cancellationToken: TestContext.Current.CancellationToken);
        }

        /// <summary>
        /// Un pedido válido: cada test cambia solo lo que prueba.
        /// </summary>
        private static ReportBreakdownRequest CreateRequest()
        {
            return new ReportBreakdownRequest
            {
                AccountIds = [AccountId],
                Grouping = ReportGrouping.Month,
                PeriodStart = new DateOnly(2026, 4, 1),
            };
        }
    }
}
