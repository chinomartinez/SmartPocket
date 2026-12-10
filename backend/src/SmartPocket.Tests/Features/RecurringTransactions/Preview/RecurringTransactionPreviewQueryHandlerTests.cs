using FluentValidation;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.RecurringTransactions.Preview;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.RecurringTransactions.Preview
{
    public class RecurringTransactionPreviewQueryHandlerTests
    {
        private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

        [Fact]
        public async Task Preview_WithValidPattern_ReturnsNextThreeDueDatesFromToday()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: el 1 de diciembre ya pasó
            var handler = CreateHandler(new RecurringTransactionPreviewRequestValidator());

            var request = new RecurringTransactionPreviewRequest
            {
                Frequency = RecurrenceFrequency.Monthly,
                Interval = 1,
                DaysOfMonth = [1, 15],
                FirstDueDate = new DateOnly(2026, 12, 1),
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
            var handler = CreateHandler(new RecurringTransactionPreviewRequestValidator());

            var request = new RecurringTransactionPreviewRequest
            {
                Frequency = RecurrenceFrequency.Once,
                FirstDueDate = new DateOnly(2026, 12, 20),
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
                new RecurringTransactionPreviewRequestValidator(),
                TestUserClock.At(new DateTimeOffset(2026, 12, 9, 1, 0, 0, TimeSpan.Zero)));

            var request = new RecurringTransactionPreviewRequest
            {
                Frequency = RecurrenceFrequency.Once,
                FirstDueDate = new DateOnly(2026, 12, 8),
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
            var handler = CreateHandler(new RecurringTransactionPreviewRequestValidator());

            var request = new RecurringTransactionPreviewRequest
            {
                Frequency = RecurrenceFrequency.Once,
                Interval = 0,
                FirstDueDate = new DateOnly(2026, 12, 20),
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
        public async Task Preview_WhenFirstDueDateIsNotAChosenDay_ReturnsErrorForFirstDueDate()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: 2026-12-16 es miércoles
            var handler = CreateHandler(new RecurringTransactionPreviewRequestValidator());

            var request = new RecurringTransactionPreviewRequest
            {
                Frequency = RecurrenceFrequency.Weekly,
                DaysOfWeek = [DayOfWeek.Monday],
                FirstDueDate = new DateOnly(2026, 12, 16),
            };

            // Act
            var result = await handler.Preview(request, cancellationToken);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Contains(result.Error, error => error.PropertyName == "FirstDueDate");
        }

        private static RecurringTransactionPreviewQueryHandler CreateHandler(
            IValidator<RecurringTransactionPreviewRequest> validator)
        {
            return new RecurringTransactionPreviewQueryHandler(validator, TestUserClock.At(Now));
        }
    }
}
