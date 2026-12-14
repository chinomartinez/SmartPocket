using FluentValidation;
using SmartPocket.Features.RecurringTransactions.Create;
using SmartPocket.Features.RecurringTransactions.Shared;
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

            var handler = CreateHandler(context, validator);

            // Act
            var result = await handler.Create(CreateCommand(), cancellationToken);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Contains(result.Error, error => error.Message == "Descripción inválida");
            Assert.Empty(context.Saved<RecurringTransaction>());
        }

        [Fact]
        public async Task Create_WithValidCommand_PersistsRuleWithItsPattern()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var context = new FakeSmartPocketContext();
            var handler = CreateHandler(context, new InlineValidator<RecurringTransactionCreateCommand>());

            // 2026-12-16 es miércoles
            var command = CreateCommand();
            command.Frequency = RecurrenceFrequency.Weekly;
            command.Interval = 2;
            command.DaysOfWeek = [DayOfWeek.Friday, DayOfWeek.Wednesday, DayOfWeek.Friday];
            command.OccurrenceCount = 6;

            // Act
            var result = await handler.Create(command, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);

            var recurring = Assert.Single(context.Saved<RecurringTransaction>());
            Assert.Equal(command.AccountId, recurring.AccountId);
            Assert.Equal(command.CategoryId, recurring.CategoryId);
            Assert.Equal(command.Description, recurring.Description);
            Assert.Equal(command.PlannedAmount, recurring.PlannedAmount);
            Assert.Equal(new DateOnly(2026, 12, 16), recurring.StartDate);
            Assert.Equal(RecurrenceFrequency.Weekly, recurring.Frequency);
            Assert.Equal(2, recurring.Interval);
            Assert.Equal([DayOfWeek.Wednesday, DayOfWeek.Friday], recurring.DaysOfWeek);
            Assert.Empty(recurring.DaysOfMonth);
            Assert.Null(recurring.EndDate);
            Assert.Equal(6, recurring.OccurrenceCount);
            Assert.Equal(recurring.Id, result.Value.Id);
        }

        private static RecurringTransactionCreateCommandHandler CreateHandler(
            FakeSmartPocketContext context,
            IValidator<RecurringTransactionCreateCommand> validator)
        {
            // Hoy: 2026-12-13 en Buenos Aires
            return new RecurringTransactionCreateCommandHandler(
                context,
                validator,
                new DueOccurrenceProcessor(context),
                TestUserClock.At(new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero)));
        }

        private static RecurringTransactionCreateCommand CreateCommand()
        {
            return new RecurringTransactionCreateCommand
            {
                AccountId = 1,
                CategoryId = 2,
                Description = "Alquiler",
                PlannedAmount = 150000,
                StartDate = new DateOnly(2026, 12, 16),
                Frequency = RecurrenceFrequency.Monthly,
                DaysOfMonth = [16],
            };
        }
    }
}
