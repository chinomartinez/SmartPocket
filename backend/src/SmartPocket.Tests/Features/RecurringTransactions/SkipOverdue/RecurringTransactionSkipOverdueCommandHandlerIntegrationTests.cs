using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.ConfirmOccurrence;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.RecurringTransactions.SkipOverdue;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.RecurringTransactions.SkipOverdue
{
    [IntegrationTest]
    public class RecurringTransactionSkipOverdueCommandHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        // Hoy: sábado 2026-11-21 en Buenos Aires
        private static readonly DateTimeOffset Now = new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);
        private static readonly DateOnly Today = new(2026, 11, 21);

        private readonly IntegrationTestFixture _fixture;
        private readonly RecurringTransactionSkipOverdueCommandHandler _handler;

        public RecurringTransactionSkipOverdueCommandHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;

            var userClock = TestUserClock.At(Now);
            _handler = new RecurringTransactionSkipOverdueCommandHandler(
                fixture.SmartPocketContext,
                new RecurringTransactionSkipOverdueCommandValidator(fixture.SmartPocketContext),
                userClock);
        }

        [Fact]
        public async Task SkipOverdue_WithOverdueTodayAndConfirmed_SkipsOnlyThePendingBeforeToday()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await AddAccount("Cuenta omitir vencidas", cancellationToken);
            var category = await AddCategory("Servicios omitir vencidas", cancellationToken);

            // Días 16 y 21 desde el 10/08: hoy (21/11) también es vencimiento
            var rule = new RecurringTransaction(account.Id, category.Id, "Internet", 25000,
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 8, 10), DaysOfMonth: [16, 21]),
                new DateOnly(2026, 8, 10));
            // Otra regla con una Vencida, que no se toca
            var other = new RecurringTransaction(account.Id, category.Id, "Gimnasio", 15000,
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]),
                new DateOnly(2026, 11, 1));

            await AddRules(cancellationToken, rule, other);
            await StoreDueOccurrences(cancellationToken, rule, other);
            await Confirm(rule, new DateOnly(2026, 10, 16), account, category, cancellationToken);

            var command = new RecurringTransactionSkipOverdueCommand { RecurringTransactionId = rule.Id };

            // Act
            var errors = await _handler.SkipOverdue(command, cancellationToken);

            // Assert: las Pendientes anteriores a hoy quedan Omitidas; la de hoy y la Confirmada, como estaban
            Assert.True(errors.IsEmpty);

            var occurrences = await _fixture.SmartPocketContext.Query<RecurringTransactionOccurrence>()
                .AsNoTracking()
                .Where(x => x.RecurringTransactionId == rule.Id)
                .OrderBy(x => x.DueDate)
                .Select(x => new { x.DueDate, x.Status })
                .ToListAsync(cancellationToken);

            Assert.Equal(
                [
                    (new DateOnly(2026, 8, 16), OccurrenceStatus.Skipped),
                    (new DateOnly(2026, 8, 21), OccurrenceStatus.Skipped),
                    (new DateOnly(2026, 9, 16), OccurrenceStatus.Skipped),
                    (new DateOnly(2026, 9, 21), OccurrenceStatus.Skipped),
                    (new DateOnly(2026, 10, 16), OccurrenceStatus.Confirmed),
                    (new DateOnly(2026, 10, 21), OccurrenceStatus.Skipped),
                    (new DateOnly(2026, 11, 16), OccurrenceStatus.Skipped),
                    (Today, OccurrenceStatus.Pending),
                ],
                occurrences.Select(x => (x.DueDate, x.Status)));

            var otherStatus = await _fixture.SmartPocketContext.Query<RecurringTransactionOccurrence>()
                .AsNoTracking()
                .Where(x => x.RecurringTransactionId == other.Id)
                .Select(x => x.Status)
                .SingleAsync(cancellationToken);

            Assert.Equal(OccurrenceStatus.Pending, otherStatus);
        }

        [Fact]
        public async Task SkipOverdue_WithAutoConfirmFailedMark_RemovesTheMark()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: con confirmación automática, la Vencida se guardó tarde, con la marca
            var account = await AddAccount("Cuenta marca", cancellationToken);
            var category = await AddCategory("Servicios marca", cancellationToken);

            var rule = new RecurringTransaction(account.Id, category.Id, "Netflix", 9000,
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]),
                new DateOnly(2026, 11, 1),
                autoConfirm: true);

            await AddRules(cancellationToken, rule);
            await StoreDueOccurrences(cancellationToken, rule);

            var command = new RecurringTransactionSkipOverdueCommand { RecurringTransactionId = rule.Id };

            // Act
            var errors = await _handler.SkipOverdue(command, cancellationToken);

            // Assert: el usuario la resolvió, así que pierde la marca (ticket 07)
            Assert.True(errors.IsEmpty);

            var occurrence = await _fixture.SmartPocketContext.Query<RecurringTransactionOccurrence>()
                .AsNoTracking()
                .SingleAsync(x => x.RecurringTransactionId == rule.Id, cancellationToken);

            Assert.Equal(OccurrenceStatus.Skipped, occurrence.Status);
            Assert.False(occurrence.AutoConfirmFailed);
        }

        [Fact]
        public async Task SkipOverdue_WithMissingRule_ReturnsError()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var command = new RecurringTransactionSkipOverdueCommand { RecurringTransactionId = 999_999 };

            // Act
            var errors = await _handler.SkipOverdue(command, cancellationToken);

            // Assert
            var error = Assert.Single(errors);
            Assert.Equal(nameof(RecurringTransactionSkipOverdueCommand.RecurringTransactionId), error.PropertyName);
        }

        private async Task Confirm(
            RecurringTransaction rule,
            DateOnly dueDate,
            Account account,
            Category category,
            CancellationToken cancellationToken)
        {
            var userClock = TestUserClock.At(Now);
            var confirmHandler = new OccurrenceConfirmCommandHandler(
                _fixture.SmartPocketContext,
                new OccurrenceConfirmCommandValidator(_fixture.SmartPocketContext, userClock),
                userClock);

            var errors = await confirmHandler.Confirm(new OccurrenceConfirmCommand
            {
                RecurringTransactionId = rule.Id,
                DueDate = dueDate,
                Amount = rule.PlannedAmount,
                PaymentDate = dueDate,
                AccountId = account.Id,
                CategoryId = category.Id,
                Description = rule.Description,
            }, cancellationToken);

            Assert.True(errors.IsEmpty);
        }

        private async Task<Account> AddAccount(string name, CancellationToken cancellationToken)
        {
            var account = new Account(
                name: name,
                icon: new Icon("wallet", "#FFFFFF"),
                currencyCode: "ARS",
                initialBalance: 0,
                includeInBalanceGlobal: true,
                isPrincipal: false);

            _fixture.SmartPocketContext.AddEntity(account);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            return account;
        }

        private async Task<Category> AddCategory(string name, CancellationToken cancellationToken)
        {
            var category = new Category(name, new Icon("home", "#FFFFFF"), isIncome: false);

            _fixture.SmartPocketContext.AddEntity(category);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            return category;
        }

        private async Task StoreDueOccurrences(CancellationToken cancellationToken, params RecurringTransaction[] rules)
        {
            var processor = new DueOccurrenceProcessor(_fixture.SmartPocketContext);

            foreach (var rule in rules)
                await processor.AddDueOccurrences(rule, Today, cancellationToken);

            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);
        }

        private async Task AddRules(CancellationToken cancellationToken, params RecurringTransaction[] rules)
        {
            foreach (var rule in rules)
                _fixture.SmartPocketContext.AddEntity(rule);

            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);
        }
    }
}
