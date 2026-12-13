using FluentValidation.TestHelper;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain;
using SmartPocket.Domain.RecurringTransactions;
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
        public async Task Validate_WithDefaultStartDate_ReturnsErrorForStartDate()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(startDate: new DateOnly()),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.StartDate);
        }

        [Theory]
        [InlineData(RecurrenceFrequency.Monthly)]
        [InlineData(RecurrenceFrequency.Once)]
        public async Task Validate_WhenStartDateIsBeforeToday_ReturnsErrorForStartDate(RecurrenceFrequency frequency)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: hoy es 2026-11-21
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(
                    frequency: frequency,
                    daysOfMonth: frequency == RecurrenceFrequency.Monthly ? [16] : [],
                    startDate: new DateOnly(2026, 11, 20)),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.StartDate);
        }

        [Fact]
        public async Task Validate_WhenStartDateIsToday_ReturnsNoErrors()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(startDate: new DateOnly(2026, 11, 21)),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Theory]
        [MemberData(nameof(ValidPatterns))]
        public async Task Validate_WithValidPattern_ReturnsNoErrors(RecurringTransactionCreateCommand command)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(command, cancellationToken: cancellationToken);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        public static TheoryData<RecurringTransactionCreateCommand> ValidPatterns() => new()
        {
            CreateCommand(frequency: RecurrenceFrequency.Once, daysOfMonth: []),
            CreateCommand(frequency: RecurrenceFrequency.Daily, interval: 10, daysOfMonth: [], occurrenceCount: 5),
            CreateCommand(
                frequency: RecurrenceFrequency.Weekly,
                interval: 2,
                daysOfMonth: [],
                daysOfWeek: [DayOfWeek.Monday, DayOfWeek.Wednesday],
                startDate: new DateOnly(2026, 12, 16)),
            CreateCommand(daysOfMonth: [1, 16], endDate: new DateOnly(2027, 6, 1)),
            CreateCommand(daysOfMonth: [31], startDate: new DateOnly(2027, 2, 28)),
            // "Comienza el" no tiene que caer en un día elegido
            CreateCommand(daysOfMonth: [1, 15]),
            CreateCommand(
                frequency: RecurrenceFrequency.Weekly,
                daysOfMonth: [],
                daysOfWeek: [DayOfWeek.Monday, DayOfWeek.Friday]),
            CreateCommand(frequency: RecurrenceFrequency.Yearly, daysOfMonth: [], endDate: new DateOnly(2026, 12, 16)),
        };

        [Fact]
        public async Task Validate_WithUnknownFrequency_ReturnsErrorForFrequency()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(frequency: (RecurrenceFrequency)0),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Frequency);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(100)]
        public async Task Validate_WithIntervalOutOfRange_ReturnsErrorForInterval(int interval)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(interval: interval),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Interval);
        }

        [Fact]
        public async Task Validate_WithWeeklyWithoutDays_ReturnsErrorForDaysOfWeek()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(frequency: RecurrenceFrequency.Weekly, daysOfMonth: [], daysOfWeek: []),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.DaysOfWeek);
        }

        [Fact]
        public async Task Validate_WithDaysOfWeekOnMonthly_ReturnsErrorForDaysOfWeek()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(daysOfWeek: [DayOfWeek.Wednesday]),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.DaysOfWeek);
        }

        [Theory]
        [InlineData(new int[0])]
        [InlineData(new[] { 0, 16 })]
        [InlineData(new[] { 16, 32 })]
        public async Task Validate_WithInvalidDaysOfMonth_ReturnsErrorForDaysOfMonth(int[] daysOfMonth)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(daysOfMonth: [.. daysOfMonth]),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.DaysOfMonth);
        }

        [Fact]
        public async Task Validate_WithDaysOfMonthOnYearly_ReturnsErrorForDaysOfMonth()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(frequency: RecurrenceFrequency.Yearly, daysOfMonth: [16]),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.DaysOfMonth);
        }

        [Fact]
        public async Task Validate_WithEndDateBeforeStartDate_ReturnsErrorForEndDate()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(endDate: new DateOnly(2026, 12, 15)),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.EndDate);
        }

        [Fact]
        public async Task Validate_WhenThereAreNoDueDatesBetweenStartAndEnd_ReturnsErrorForEndDate()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: ejemplo de H16, cada mes los días 2, 3 y 4, del 09/12 al 20/12
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(
                    daysOfMonth: [2, 3, 4],
                    startDate: new DateOnly(2026, 12, 9),
                    endDate: new DateOnly(2026, 12, 20)),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.EndDate)
                .WithErrorMessage("Entre esas fechas no hay vencimientos.");
            result.ShouldNotHaveValidationErrorFor(x => x.StartDate);
        }

        [Fact]
        public async Task Validate_WhenTheOnlyDueDateIsTheEndDate_ReturnsNoErrors()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: "Termina el" está incluido
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(
                    daysOfMonth: [2],
                    startDate: new DateOnly(2026, 12, 9),
                    endDate: new DateOnly(2027, 1, 2)),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public async Task Validate_WithEndDateAndOccurrenceCount_ReturnsErrorForEndDate()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(endDate: new DateOnly(2027, 6, 1), occurrenceCount: 3),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.EndDate);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(1001)]
        public async Task Validate_WithOccurrenceCountOutOfRange_ReturnsErrorForOccurrenceCount(int occurrenceCount)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();

            // Act
            var result = await validator.TestValidateAsync(
                CreateCommand(occurrenceCount: occurrenceCount),
                cancellationToken: cancellationToken);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.OccurrenceCount);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Validate_WithEndOnOnce_ReturnsErrorForTheEnd(bool byDate)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var validator = CreateValidator();
            var command = byDate
                ? CreateCommand(frequency: RecurrenceFrequency.Once, daysOfMonth: [], endDate: new DateOnly(2027, 1, 1))
                : CreateCommand(frequency: RecurrenceFrequency.Once, daysOfMonth: [], occurrenceCount: 1);

            // Act
            var result = await validator.TestValidateAsync(command, cancellationToken: cancellationToken);

            // Assert
            if (byDate)
                result.ShouldHaveValidationErrorFor(x => x.EndDate);
            else
                result.ShouldHaveValidationErrorFor(x => x.OccurrenceCount);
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
                TestUserClock.At(Now));
        }

        private static RecurringTransactionCreateCommand CreateCommand(
            int accountId = 1,
            int categoryId = 2,
            string description = "Alquiler",
            decimal plannedAmount = 150000,
            DateOnly? startDate = null,
            RecurrenceFrequency frequency = RecurrenceFrequency.Monthly,
            int interval = 1,
            List<DayOfWeek>? daysOfWeek = null,
            List<int>? daysOfMonth = null,
            DateOnly? endDate = null,
            int? occurrenceCount = null)
        {
            return new RecurringTransactionCreateCommand
            {
                AccountId = accountId,
                CategoryId = categoryId,
                Description = description,
                PlannedAmount = plannedAmount,
                StartDate = startDate ?? new DateOnly(2026, 12, 16),
                Frequency = frequency,
                Interval = interval,
                DaysOfWeek = daysOfWeek ?? [],
                DaysOfMonth = daysOfMonth ?? [16],
                EndDate = endDate,
                OccurrenceCount = occurrenceCount,
            };
        }
    }
}
