using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.Features.RecurringTransactions.Shared
{
    [IntegrationTest]
    public class DueOccurrenceProcessorIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private readonly IntegrationTestFixture _fixture;
        private readonly DueOccurrenceProcessor _processor;

        public DueOccurrenceProcessorIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
            _processor = new DueOccurrenceProcessor(fixture.SmartPocketContext);
        }

        [Fact]
        public async Task ProcessAll_OnDueDate_StoresPendingWithTemplateCopy()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 16, creada el 10/12
            var rule = await AddRule(
                "Internet",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 10), DaysOfMonth: [16]),
                generatesFrom: new DateOnly(2026, 12, 10),
                cancellationToken);

            // Act
            await _processor.ProcessAll(new DateOnly(2026, 12, 16), cancellationToken);

            // Assert
            var occurrence = Assert.Single(await GetOccurrences(rule.Id, cancellationToken));
            Assert.Equal(new DateOnly(2026, 12, 16), occurrence.DueDate);
            Assert.Equal(OccurrenceStatus.Pending, occurrence.Status);
            Assert.Equal(rule.AccountId, occurrence.AccountId);
            Assert.Equal(rule.CategoryId, occurrence.CategoryId);
            Assert.Equal("Internet", occurrence.Description);
            Assert.Equal(25000, occurrence.PlannedAmount);
        }

        [Fact]
        public async Task ProcessAll_AfterSeveralDaysDown_StoresTheMissingOnesWithoutDuplicating()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: diaria desde el 01/12; el job corrió el 02/12 y el servidor estuvo caído hasta el 05/12
            var rule = await AddRule(
                "Café",
                new RecurrencePattern(RecurrenceFrequency.Daily, new DateOnly(2026, 12, 1)),
                generatesFrom: new DateOnly(2026, 12, 1),
                cancellationToken);

            await _processor.ProcessAll(new DateOnly(2026, 12, 2), cancellationToken);
            var storedBefore = await GetOccurrences(rule.Id, cancellationToken);

            // Act
            await _processor.ProcessAll(new DateOnly(2026, 12, 5), cancellationToken);

            // Assert: las del 01 y 02 siguen siendo las mismas filas; se agregan del 03 al 05
            var occurrences = await GetOccurrences(rule.Id, cancellationToken);
            Assert.Equal(
                [
                    new DateOnly(2026, 12, 1),
                    new DateOnly(2026, 12, 2),
                    new DateOnly(2026, 12, 3),
                    new DateOnly(2026, 12, 4),
                    new DateOnly(2026, 12, 5),
                ],
                occurrences.Select(x => x.DueDate));
            Assert.Equal(storedBefore.Select(x => x.Id), occurrences.Take(2).Select(x => x.Id));
            Assert.All(occurrences, x => Assert.Equal(OccurrenceStatus.Pending, x.Status));
        }

        [Fact]
        public async Task ProcessAll_RunTwiceTheSameDay_DoesNotDuplicate()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var today = new DateOnly(2026, 12, 7);
            var rule = await AddRule(
                "Clases",
                new RecurrencePattern(RecurrenceFrequency.Weekly, new DateOnly(2026, 12, 1), DaysOfWeek: [DayOfWeek.Monday]),
                generatesFrom: new DateOnly(2026, 12, 1),
                cancellationToken);

            await _processor.ProcessAll(today, cancellationToken);

            // Act
            await _processor.ProcessAll(today, cancellationToken);

            // Assert
            var occurrence = Assert.Single(await GetOccurrences(rule.Id, cancellationToken));
            Assert.Equal(today, occurrence.DueDate);
        }

        [Fact]
        public async Task ProcessAll_WithDueDatesBeforeTheRuleGeneratesFrom_DoesNotStoreThem()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: "Comienza el" 01/12 pero la regla genera desde el 04/12 (el hueco, H6)
            var rule = await AddRule(
                "Diario",
                new RecurrencePattern(RecurrenceFrequency.Daily, new DateOnly(2026, 12, 1)),
                generatesFrom: new DateOnly(2026, 12, 4),
                cancellationToken);

            // Act
            await _processor.ProcessAll(new DateOnly(2026, 12, 5), cancellationToken);

            // Assert
            var occurrences = await GetOccurrences(rule.Id, cancellationToken);
            Assert.Equal(
                [new DateOnly(2026, 12, 4), new DateOnly(2026, 12, 5)],
                occurrences.Select(x => x.DueDate));
        }

        [Fact]
        public async Task ProcessAll_WithFutureDueDates_DoesNotStoreThem()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var rule = await AddRule(
                "Seguro",
                new RecurrencePattern(RecurrenceFrequency.Yearly, new DateOnly(2026, 12, 20)),
                generatesFrom: new DateOnly(2026, 12, 1),
                cancellationToken);

            // Act
            await _processor.ProcessAll(new DateOnly(2026, 12, 19), cancellationToken);

            // Assert
            Assert.Empty(await GetOccurrences(rule.Id, cancellationToken));
        }

        private async Task<RecurringTransaction> AddRule(
            string description,
            RecurrencePattern pattern,
            DateOnly generatesFrom,
            CancellationToken cancellationToken)
        {
            var account = new Account(
                name: $"Cuenta {description}",
                icon: new Icon("wallet", "#FFFFFF"),
                currencyCode: "ARS",
                initialBalance: 0,
                includeInBalanceGlobal: true,
                isPrincipal: false);

            var category = new Category($"Categoría {description}", new Icon("home", "#FFFFFF"), isIncome: false);

            _fixture.SmartPocketContext.AddEntity(account);
            _fixture.SmartPocketContext.AddEntity(category);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            var rule = new RecurringTransaction(account.Id, category.Id, description, 25000, pattern, generatesFrom);

            _fixture.SmartPocketContext.AddEntity(rule);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            return rule;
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
    }
}
