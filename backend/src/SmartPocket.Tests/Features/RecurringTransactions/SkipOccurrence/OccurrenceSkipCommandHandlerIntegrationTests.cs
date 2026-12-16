using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.ConfirmOccurrence;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.RecurringTransactions.SkipOccurrence;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.RecurringTransactions.SkipOccurrence
{
    [IntegrationTest]
    public class OccurrenceSkipCommandHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        // Hoy: jueves 2026-12-10 en Buenos Aires
        private static readonly DateTimeOffset Now = new(2026, 12, 10, 15, 0, 0, TimeSpan.Zero);
        private static readonly DateOnly Today = new(2026, 12, 10);

        private readonly IntegrationTestFixture _fixture;
        private readonly OccurrenceSkipCommandHandler _handler;

        public OccurrenceSkipCommandHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;

            var userClock = TestUserClock.At(Now);
            _handler = new OccurrenceSkipCommandHandler(
                fixture.SmartPocketContext,
                new OccurrenceSkipCommandValidator(fixture.SmartPocketContext),
                userClock);
        }

        [Fact]
        public async Task Skip_WhenPendingOfToday_LeavesItSkippedWithoutTransaction()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 10, ya guardada como Pendiente
            var (rule, _, _) = await AddRuleWithStoredOccurrences(
                "Alquiler",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [10]),
                cancellationToken);

            // Act
            var result = await _handler.Skip(Command(rule, Today), cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await GetOccurrences(rule.Id, cancellationToken));
            Assert.Equal(OccurrenceStatus.Skipped, occurrence.Status);
            Assert.Null(occurrence.TransactionId);
            Assert.Null(occurrence.ConfirmedBy);
            Assert.Equal("Alquiler", occurrence.Description);
            Assert.Equal(25000, occurrence.PlannedAmount);
        }

        [Fact]
        public async Task Skip_WhenScheduledInAdvance_StoresItSkippedWithTheTemplateCopy()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 16; todavía no venció, así que no hay nada guardado
            var (rule, account, category) = await AddRuleWithStoredOccurrences(
                "Internet",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [16]),
                cancellationToken);

            // Act
            var result = await _handler.Skip(Command(rule, new DateOnly(2027, 1, 16)), cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await GetOccurrences(rule.Id, cancellationToken));
            Assert.Equal(new DateOnly(2027, 1, 16), occurrence.DueDate);
            Assert.Equal(OccurrenceStatus.Skipped, occurrence.Status);
            Assert.Null(occurrence.TransactionId);
            Assert.Equal("Internet", occurrence.Description);
            Assert.Equal(25000, occurrence.PlannedAmount);
            Assert.Equal(account.Id, occurrence.AccountId);
            Assert.Equal(category.Id, occurrence.CategoryId);
        }

        [Fact]
        public async Task Skip_WhenConfirmed_DeletesTheTransactionAndLeavesItSkipped()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: vence hoy y ya está confirmada a mano (C5)
            var (rule, account, category) = await AddRuleWithStoredOccurrences(
                "Seguro",
                new RecurrencePattern(RecurrenceFrequency.Once, Today),
                cancellationToken);

            await ConfirmOccurrence(rule, account, category, Today, cancellationToken);
            var transactionId = Assert.Single(await GetOccurrences(rule.Id, cancellationToken)).TransactionId!.Value;

            // Act
            var result = await _handler.Skip(Command(rule, Today), cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await GetOccurrences(rule.Id, cancellationToken));
            Assert.Equal(OccurrenceStatus.Skipped, occurrence.Status);
            Assert.Null(occurrence.TransactionId);
            Assert.Null(occurrence.ConfirmedBy);

            // Soft delete: el pago deja de contar para el saldo
            var transaction = await FindTransactionIncludingDeleted(transactionId, cancellationToken);
            Assert.NotNull(transaction);
            Assert.True(transaction.IsDeleted);
        }

        [Fact]
        public async Task Skip_WhenOverdue_LeavesItSkippedAndTheOthersPending()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: diaria desde el 08/12; el 08, 09 y 10 están guardadas como Pendientes
            var (rule, _, _) = await AddRuleWithStoredOccurrences(
                "Diario",
                new RecurrencePattern(RecurrenceFrequency.Daily, new DateOnly(2026, 12, 8)),
                cancellationToken);

            // Act
            var result = await _handler.Skip(Command(rule, new DateOnly(2026, 12, 8)), cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);
            Assert.Equal(
                [
                    (new DateOnly(2026, 12, 8), OccurrenceStatus.Skipped),
                    (new DateOnly(2026, 12, 9), OccurrenceStatus.Pending),
                    (Today, OccurrenceStatus.Pending),
                ],
                (await GetOccurrences(rule.Id, cancellationToken)).Select(x => (x.DueDate, x.Status)));
        }

        [Theory]
        [InlineData("regla inexistente", nameof(OccurrenceSkipCommand.RecurringTransactionId))]
        [InlineData("fecha que no está en la regla", nameof(OccurrenceSkipCommand.DueDate))]
        [InlineData("fecha pasada sin guardar (el hueco)", nameof(OccurrenceSkipCommand.DueDate))]
        [InlineData("ya omitida", nameof(OccurrenceSkipCommand.DueDate))]
        public async Task Skip_WithInvalidData_ReturnsTheErrorOnTheFieldAndChangesNothing(
            string scenario,
            string expectedProperty)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 10, "Comienza el" 01/11 pero genera desde el 01/12:
            // el 10/11 es del hueco y no está guardado; el 10/12 está Pendiente
            var (rule, _, _) = await AddRuleWithStoredOccurrences(
                $"Inválida {scenario}",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [10]),
                cancellationToken,
                generatesFrom: new DateOnly(2026, 12, 1));

            var command = Command(rule, Today);
            var expectedStatus = OccurrenceStatus.Pending;

            switch (scenario)
            {
                case "regla inexistente": command.RecurringTransactionId = 999999; break;
                case "fecha que no está en la regla": command.DueDate = new DateOnly(2027, 1, 11); break;
                case "fecha pasada sin guardar (el hueco)": command.DueDate = new DateOnly(2026, 11, 10); break;
                case "ya omitida":
                    Assert.True((await _handler.Skip(Command(rule, Today), cancellationToken)).IsEmpty);
                    expectedStatus = OccurrenceStatus.Skipped;
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(scenario));
            }

            // Act
            var result = await _handler.Skip(command, cancellationToken);

            // Assert
            var error = Assert.Single(result);
            Assert.Equal(expectedProperty, error.PropertyName);

            var occurrence = Assert.Single(await GetOccurrences(rule.Id, cancellationToken));
            Assert.Equal((Today, expectedStatus), (occurrence.DueDate, occurrence.Status));
        }

        private static OccurrenceSkipCommand Command(RecurringTransaction rule, DateOnly dueDate)
        {
            return new OccurrenceSkipCommand
            {
                RecurringTransactionId = rule.Id,
                DueDate = dueDate,
            };
        }

        private async Task<(RecurringTransaction Rule, Account Account, Category Category)> AddRuleWithStoredOccurrences(
            string description,
            RecurrencePattern pattern,
            CancellationToken cancellationToken,
            DateOnly? generatesFrom = null,
            bool storeDueOccurrences = true)
        {
            var account = await RecurringTestData.AddAccount(_fixture, $"Cuenta {description}", cancellationToken);
            var category = await RecurringTestData.AddCategory(_fixture, $"Categoría {description}", cancellationToken);

            var rule = new RecurringTransaction(
                account.Id, category.Id, description, 25000, pattern, generatesFrom ?? pattern.StartDate);

            _fixture.SmartPocketContext.AddEntity(rule);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            if (storeDueOccurrences)
            {
                await new DueOccurrenceProcessor(_fixture.SmartPocketContext)
                    .AddDueOccurrences(rule, Today, cancellationToken);
                await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);
            }

            return (rule, account, category);
        }

        private async Task ConfirmOccurrence(
            RecurringTransaction rule,
            Account account,
            Category category,
            DateOnly dueDate,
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
                Amount = 26000,
                PaymentDate = Today,
                AccountId = account.Id,
                CategoryId = category.Id,
                Description = rule.Description,
            }, cancellationToken);

            Assert.True(errors.IsEmpty);
        }

        private async Task<List<RecurringTransactionOccurrence>> GetOccurrences(
            int ruleId,
            CancellationToken cancellationToken)
        {
            _fixture.SmartPocketContext.DiscardAllChanges();

            return await _fixture.SmartPocketContext.Query<RecurringTransactionOccurrence>()
                .AsNoTracking()
                .Where(x => x.RecurringTransactionId == ruleId)
                .OrderBy(x => x.DueDate)
                .ToListAsync(cancellationToken);
        }

        private async Task<Transaction?> FindTransactionIncludingDeleted(int transactionId, CancellationToken cancellationToken)
        {
            return await _fixture.SmartPocketContext.Query<Transaction>()
                .IgnoreQueryFilters()
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == transactionId, cancellationToken);
        }
    }
}
