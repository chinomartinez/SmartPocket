using FluentValidation;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.RecurringTransactions.Preview;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.RecurringTransactions.Preview
{
    public class RecurringTransactionPreviewQueryHandlerTests
    {
        private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

        // Al crear, el preview no lee la base.
        private static readonly FakeSmartPocketContext Context = new();

        [Fact]
        public async Task Preview_WithValidPattern_ReturnsNextThreeDueDatesFromToday()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: el 1 de diciembre ya pasó
            var handler = CreateHandler(new RecurringTransactionPreviewRequestValidator(Context));

            var request = new RecurringTransactionPreviewRequest
            {
                Frequency = RecurrenceFrequency.Monthly,
                Interval = 1,
                DaysOfMonth = [1, 15],
                StartDate = new DateOnly(2026, 12, 1),
            };

            // Act
            var result = await handler.Preview(request, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(
                [new DateOnly(2026, 12, 15), new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 15)],
                result.Value.DueDates);
        }

        [Fact]
        public async Task Preview_WithOnce_ReturnsSingleDueDate()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var handler = CreateHandler(new RecurringTransactionPreviewRequestValidator(Context));

            var request = new RecurringTransactionPreviewRequest
            {
                Frequency = RecurrenceFrequency.Once,
                StartDate = new DateOnly(2026, 12, 20),
            };

            // Act
            var result = await handler.Preview(request, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal([new DateOnly(2026, 12, 20)], result.Value.DueDates);
        }

        [Fact]
        public async Task Preview_AtNightInBuenosAires_IncludesTodaysDueDate()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: 22:00 del 08/12 en Argentina, ya 09/12 en UTC
            var handler = new RecurringTransactionPreviewQueryHandler(
                Context,
                new RecurringTransactionPreviewRequestValidator(Context),
                TestUserClock.At(new DateTimeOffset(2026, 12, 9, 1, 0, 0, TimeSpan.Zero)));

            var request = new RecurringTransactionPreviewRequest
            {
                Frequency = RecurrenceFrequency.Once,
                StartDate = new DateOnly(2026, 12, 8),
            };

            // Act
            var result = await handler.Preview(request, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal([new DateOnly(2026, 12, 8)], result.Value.DueDates);
        }

        [Fact]
        public async Task Preview_WithOnceAndZeroInterval_ReturnsSingleDueDate()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: el intervalo no aplica a la frecuencia única
            var handler = CreateHandler(new RecurringTransactionPreviewRequestValidator(Context));

            var request = new RecurringTransactionPreviewRequest
            {
                Frequency = RecurrenceFrequency.Once,
                Interval = 0,
                StartDate = new DateOnly(2026, 12, 20),
            };

            // Act
            var result = await handler.Preview(request, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal([new DateOnly(2026, 12, 20)], result.Value.DueDates);
        }

        [Fact]
        public async Task Preview_WhenValidationFails_ReturnsErrors()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = new InlineValidator<RecurringTransactionPreviewRequest>();
            validator.RuleFor(x => x.Interval).Must(_ => false).WithMessage("Intervalo inválido");

            var handler = CreateHandler(validator);

            // Act
            var result = await handler.Preview(new RecurringTransactionPreviewRequest(), cancellationToken);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Contains(result.Error, error => error.Message == "Intervalo inválido");
        }

        [Fact]
        public async Task Preview_WhenStartDateIsNotAChosenDay_StartsOnTheFirstChosenDay()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: 2026-12-16 es miércoles; el primer lunes es el 21
            var handler = CreateHandler(new RecurringTransactionPreviewRequestValidator(Context));

            var request = new RecurringTransactionPreviewRequest
            {
                Frequency = RecurrenceFrequency.Weekly,
                DaysOfWeek = [DayOfWeek.Monday],
                StartDate = new DateOnly(2026, 12, 16),
            };

            // Act
            var result = await handler.Preview(request, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(
                [new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 28), new DateOnly(2027, 1, 4)],
                result.Value.DueDates);
        }

        [Fact]
        public async Task Preview_WhenThereAreNoDueDates_ReturnsErrorForEndDate()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var handler = CreateHandler(new RecurringTransactionPreviewRequestValidator(Context));

            var request = new RecurringTransactionPreviewRequest
            {
                Frequency = RecurrenceFrequency.Monthly,
                DaysOfMonth = [2, 3, 4],
                StartDate = new DateOnly(2026, 12, 9),
                EndDate = new DateOnly(2026, 12, 20),
            };

            // Act
            var result = await handler.Preview(request, cancellationToken);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Contains(result.Error, error => error.PropertyName == "EndDate");
        }

        private static RecurringTransactionPreviewQueryHandler CreateHandler(
            IValidator<RecurringTransactionPreviewRequest> validator)
        {
            return new RecurringTransactionPreviewQueryHandler(Context, validator, TestUserClock.At(Now));
        }
    }
}
