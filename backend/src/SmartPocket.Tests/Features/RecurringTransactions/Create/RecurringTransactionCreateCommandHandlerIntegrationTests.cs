using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.Create;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.RecurringTransactions.Create
{
    [IntegrationTest]
    public class RecurringTransactionCreateCommandHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private readonly IntegrationTestFixture _fixture;
        private readonly RecurringTransactionCreateCommandHandler _handler;

        public RecurringTransactionCreateCommandHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
            _handler = fixture.GetHandler<RecurringTransactionCreateCommandHandler>();
        }

        [Fact]
        public async Task Create_WithValidCommand_PersistsRuleWithGeneratedId()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = new Account(
                name: "Cuenta recurrente",
                icon: new Icon("wallet", "#FFFFFF"),
                currencyCode: "ARS",
                initialBalance: 0,
                includeInBalanceGlobal: true,
                isPrincipal: false);

            var category = new Category("Alquiler", new Icon("home", "#FFFFFF"), isIncome: false);

            _fixture.SmartPocketContext.AddEntity(account);
            _fixture.SmartPocketContext.AddEntity(category);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            var command = new RecurringTransactionCreateCommand
            {
                AccountId = account.Id,
                CategoryId = category.Id,
                Description = "Alquiler integración",
                PlannedAmount = 150000,
                StartDate = new DateOnly(2030, 12, 16),
                Frequency = RecurrenceFrequency.Monthly,
                Interval = 3,
                DaysOfMonth = [31, 20], // "Comienza el" no tiene que caer en un día elegido
                EndDate = new DateOnly(2031, 12, 31),
            };

            // Act
            var result = await _handler.Create(command, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.True(result.Value.Id > 0);

            _fixture.SmartPocketContext.DiscardAllChanges();

            var persisted = await _fixture.SmartPocketContext.Query<RecurringTransaction>()
                .Where(x => x.Id == result.Value.Id)
                .Select(x => new
                {
                    x.AccountId,
                    x.CategoryId,
                    x.Description,
                    x.PlannedAmount,
                    x.StartDate,
                    x.Frequency,
                    x.Interval,
                    x.DaysOfWeek,
                    x.DaysOfMonth,
                    x.EndDate,
                    x.OccurrenceCount,
                })
                .FirstAsync(cancellationToken);

            Assert.Equal(command.AccountId, persisted.AccountId);
            Assert.Equal(command.CategoryId, persisted.CategoryId);
            Assert.Equal(command.Description, persisted.Description);
            Assert.Equal(command.PlannedAmount, persisted.PlannedAmount);
            Assert.Equal(command.StartDate, persisted.StartDate);
            Assert.Equal(RecurrenceFrequency.Monthly, persisted.Frequency);
            Assert.Equal(3, persisted.Interval);
            Assert.Empty(persisted.DaysOfWeek);
            Assert.Equal([20, 31], persisted.DaysOfMonth);
            Assert.Equal(new DateOnly(2031, 12, 31), persisted.EndDate);
            Assert.Null(persisted.OccurrenceCount);
        }

        [Fact]
        public async Task Create_WithRuleDueToday_StoresTodayAsPending()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: hoy es miércoles 2026-12-16 en Buenos Aires
            var today = new DateOnly(2026, 12, 16);
            var handler = CreateHandlerAt(new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero));
            var (account, category) = await AddAccountAndCategory("Vence hoy", cancellationToken);

            var command = new RecurringTransactionCreateCommand
            {
                AccountId = account.Id,
                CategoryId = category.Id,
                Description = "Gimnasio",
                PlannedAmount = 30000,
                StartDate = today,
                Frequency = RecurrenceFrequency.Monthly,
                DaysOfMonth = [16],
            };

            // Act
            var result = await handler.Create(command, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);

            _fixture.SmartPocketContext.DiscardAllChanges();

            var rule = await _fixture.SmartPocketContext.Query<RecurringTransaction>()
                .FirstAsync(x => x.Id == result.Value.Id, cancellationToken);
            Assert.Equal(today, rule.GeneratesFrom);

            var occurrence = await _fixture.SmartPocketContext.Query<RecurringTransactionOccurrence>()
                .SingleAsync(x => x.RecurringTransactionId == result.Value.Id, cancellationToken);
            Assert.Equal(today, occurrence.DueDate);
            Assert.Equal(OccurrenceStatus.Pending, occurrence.Status);
            Assert.Equal(account.Id, occurrence.AccountId);
            Assert.Equal(category.Id, occurrence.CategoryId);
            Assert.Equal("Gimnasio", occurrence.Description);
            Assert.Equal(30000, occurrence.PlannedAmount);
        }

        [Fact]
        public async Task Create_WithAutoConfirmAndRuleDueToday_StoresTodayConfirmedAutomatically()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: hoy es miércoles 2026-12-16 en Buenos Aires
            var today = new DateOnly(2026, 12, 16);
            var handler = CreateHandlerAt(new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero));
            var (account, category) = await AddAccountAndCategory("Automática hoy", cancellationToken);

            var command = new RecurringTransactionCreateCommand
            {
                AccountId = account.Id,
                CategoryId = category.Id,
                Description = "Música",
                PlannedAmount = 8000,
                StartDate = today,
                Frequency = RecurrenceFrequency.Monthly,
                DaysOfMonth = [16],
                AutoConfirm = true,
            };

            // Act
            var result = await handler.Create(command, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);

            _fixture.SmartPocketContext.DiscardAllChanges();

            var rule = await _fixture.SmartPocketContext.Query<RecurringTransaction>()
                .FirstAsync(x => x.Id == result.Value.Id, cancellationToken);
            Assert.True(rule.AutoConfirm);

            var occurrence = await _fixture.SmartPocketContext.Query<RecurringTransactionOccurrence>()
                .Include(x => x.Transaction)
                .SingleAsync(x => x.RecurringTransactionId == result.Value.Id, cancellationToken);
            Assert.Equal(OccurrenceStatus.Confirmed, occurrence.Status);
            Assert.Equal(OccurrenceConfirmedBy.Automatic, occurrence.ConfirmedBy);
            Assert.NotNull(occurrence.Transaction);
            Assert.Equal(8000, occurrence.Transaction.Amount);
            Assert.Equal(today, occurrence.Transaction.EffectiveDate);
            Assert.Equal(account.Id, occurrence.Transaction.AccountId);
            Assert.Equal(category.Id, occurrence.Transaction.CategoryId);
            Assert.Equal("Música", occurrence.Transaction.Description);
        }

        [Fact]
        public async Task Create_WithFirstDueDateAfterToday_StoresNoOccurrence()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: hoy 2026-12-16; "Comienza el" hoy, pero el primer vencimiento es el 20/12
            var handler = CreateHandlerAt(new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero));
            var (account, category) = await AddAccountAndCategory("Vence después", cancellationToken);

            var command = new RecurringTransactionCreateCommand
            {
                AccountId = account.Id,
                CategoryId = category.Id,
                Description = "Expensas",
                PlannedAmount = 60000,
                StartDate = new DateOnly(2026, 12, 16),
                Frequency = RecurrenceFrequency.Monthly,
                DaysOfMonth = [20],
            };

            // Act
            var result = await handler.Create(command, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);

            _fixture.SmartPocketContext.DiscardAllChanges();

            Assert.False(await _fixture.SmartPocketContext.Query<RecurringTransactionOccurrence>()
                .AnyAsync(x => x.RecurringTransactionId == result.Value.Id, cancellationToken));
        }

        private RecurringTransactionCreateCommandHandler CreateHandlerAt(DateTimeOffset utcNow)
        {
            var context = _fixture.SmartPocketContext;
            var userClock = TestUserClock.At(utcNow);

            return new RecurringTransactionCreateCommandHandler(
                context,
                new RecurringTransactionCreateCommandValidator(context, userClock),
                new DueOccurrenceProcessor(context),
                userClock);
        }

        private async Task<(Account Account, Category Category)> AddAccountAndCategory(
            string name,
            CancellationToken cancellationToken)
        {
            var account = new Account(
                name: $"Cuenta {name}",
                icon: new Icon("wallet", "#FFFFFF"),
                currencyCode: "ARS",
                initialBalance: 0,
                includeInBalanceGlobal: true,
                isPrincipal: false);

            var category = new Category($"Categoría {name}", new Icon("home", "#FFFFFF"), isIncome: false);

            _fixture.SmartPocketContext.AddEntity(account);
            _fixture.SmartPocketContext.AddEntity(category);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            return (account, category);
        }
    }
}
