using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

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
                new RecurrencePattern(RecurrenceFrequency.Yearly, new DateOnly(2026, 12, 16)),
                generatesFrom: new DateOnly(2026, 12, 1),
                cancellationToken);

            // Act
            await _processor.ProcessAll(new DateOnly(2026, 12, 15), cancellationToken);

            // Assert
            Assert.Empty(await GetOccurrences(rule.Id, cancellationToken));
        }

        [Fact]
        public async Task ProcessAll_WithAutoConfirmOnDueDate_StoresConfirmedAutomaticallyWithPlannedTransaction()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 16 con confirmación automática; el job corre el 16/12
            var today = new DateOnly(2026, 12, 16);
            var rule = await AddRule(
                "Streaming",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 10), DaysOfMonth: [16]),
                generatesFrom: new DateOnly(2026, 12, 10),
                cancellationToken,
                autoConfirm: true);

            // Act
            await _processor.ProcessAll(today, cancellationToken);

            // Assert: Confirmada automática, con el monto planificado y la fecha de pago igual al vencimiento
            var occurrence = Assert.Single(await GetOccurrences(rule.Id, cancellationToken));
            Assert.Equal(OccurrenceStatus.Confirmed, occurrence.Status);
            Assert.Equal(OccurrenceConfirmedBy.Automatic, occurrence.ConfirmedBy);
            Assert.False(occurrence.AutoConfirmFailed);

            var transaction = await _fixture.SmartPocketContext.Query<Transaction>()
                .AsNoTracking()
                .SingleAsync(x => x.Id == occurrence.TransactionId, cancellationToken);
            Assert.Equal(25000, transaction.Amount);
            Assert.Equal(today, transaction.EffectiveDate);
            Assert.Equal(rule.AccountId, transaction.AccountId);
            Assert.Equal(rule.CategoryId, transaction.CategoryId);
            Assert.Equal("Streaming", transaction.Description);
            Assert.False(transaction.IsIncome);
            Assert.Equal(TransactionSourceType.RecurringTransaction, transaction.TransactionSourceId);
        }

        [Fact]
        public async Task ProcessAll_WithAutoConfirmAndADeletedIncomeCategory_RecordsItAsIncome()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: sueldo mensual día 14 con confirmación automática; su categoría de ingreso se eliminó
            var today = new DateOnly(2026, 12, 14);
            var context = _fixture.SmartPocketContext;
            var account = await RecurringTestData.AddAccount(_fixture, "Cuenta sueldo", cancellationToken);
            var salary = new Category("Sueldo eliminado", new Icon("home", "#FFFFFF"), isIncome: true);
            context.AddEntity(salary);
            await context.SaveChangesAsync(cancellationToken);

            var rule = new RecurringTransaction(account.Id, salary.Id, "Sueldo", 25000,
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 10), DaysOfMonth: [14]),
                new DateOnly(2026, 12, 10),
                autoConfirm: true);
            context.AddEntity(rule);
            await context.SaveChangesAsync(cancellationToken);

            context.DiscardAllChanges();
            await context.Query<Category>()
                .Where(x => x.Id == salary.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsDeleted, true), cancellationToken);

            // Act
            await _processor.ProcessAll(today, cancellationToken);

            // Assert
            var occurrence = Assert.Single(await GetOccurrences(rule.Id, cancellationToken));
            var transaction = await context.Query<Transaction>()
                .AsNoTracking()
                .SingleAsync(x => x.Id == occurrence.TransactionId, cancellationToken);
            Assert.True(transaction.IsIncome);
        }

        [Fact]
        public async Task ProcessAll_WithAutoConfirmProcessedLate_StoresPendingWithTheMark()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: diaria del 13/12 al 15/12 con confirmación automática; el servidor estuvo caído
            // y procesa recién el 15/12
            var rule = await AddRule(
                "Diario automático",
                new RecurrencePattern(RecurrenceFrequency.Daily, new DateOnly(2026, 12, 13), EndDate: new DateOnly(2026, 12, 15)),
                generatesFrom: new DateOnly(2026, 12, 13),
                cancellationToken,
                autoConfirm: true);

            // Act
            await _processor.ProcessAll(new DateOnly(2026, 12, 15), cancellationToken);

            // Assert: las del 13 y 14 quedan Pendientes con la marca, sin pago; la de hoy se confirma
            var occurrences = await GetOccurrences(rule.Id, cancellationToken);
            Assert.Collection(
                occurrences,
                x => AssertPendingWithMark(x, new DateOnly(2026, 12, 13)),
                x => AssertPendingWithMark(x, new DateOnly(2026, 12, 14)),
                x =>
                {
                    Assert.Equal(new DateOnly(2026, 12, 15), x.DueDate);
                    Assert.Equal(OccurrenceStatus.Confirmed, x.Status);
                    Assert.False(x.AutoConfirmFailed);
                });

            static void AssertPendingWithMark(RecurringTransactionOccurrence occurrence, DateOnly dueDate)
            {
                Assert.Equal(dueDate, occurrence.DueDate);
                Assert.Equal(OccurrenceStatus.Pending, occurrence.Status);
                Assert.True(occurrence.AutoConfirmFailed);
                Assert.Null(occurrence.TransactionId);
                Assert.Null(occurrence.ConfirmedBy);
            }
        }

        [Fact]
        public async Task ProcessAll_WithoutAutoConfirmProcessedLate_StoresPendingWithoutTheMark()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var rule = await AddRule(
                "Diario manual",
                new RecurrencePattern(RecurrenceFrequency.Daily, new DateOnly(2026, 12, 13)),
                generatesFrom: new DateOnly(2026, 12, 13),
                cancellationToken);

            // Act
            await _processor.ProcessAll(new DateOnly(2026, 12, 14), cancellationToken);

            // Assert
            var occurrences = await GetOccurrences(rule.Id, cancellationToken);
            Assert.All(occurrences, x =>
            {
                Assert.Equal(OccurrenceStatus.Pending, x.Status);
                Assert.False(x.AutoConfirmFailed);
            });
        }

        [Theory]
        [InlineData(10)] // el mismo día
        [InlineData(12)] // días después
        public async Task ProcessAll_AfterUndoingAnAutomaticConfirmation_DoesNotConfirmItAgain(int processDay)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 10 con confirmación automática; hoy 10/12 se confirmó sola y el
            // usuario la deshizo
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                $"Deshecha {processDay}",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [10]),
                cancellationToken,
                autoConfirm: true);

            await OccurrenceTestData.Undo(_fixture, rule, RecurringTestData.Today, cancellationToken);

            // Act
            await _processor.ProcessAll(new DateOnly(2026, 12, processDay), cancellationToken);

            // Assert: sigue Pendiente, sin pago y sin la marca
            var occurrence = Assert.Single(await GetOccurrences(rule.Id, cancellationToken));
            Assert.Equal(OccurrenceStatus.Pending, occurrence.Status);
            Assert.Null(occurrence.TransactionId);
            Assert.Null(occurrence.ConfirmedBy);
            Assert.False(occurrence.AutoConfirmFailed);
        }

        [Fact]
        public async Task ProcessAll_OnTheDueDateOfOneSkippedInAdvance_LeavesItSkipped()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 12 con confirmación automática, omitida por adelantado el 10/12
            var dueDate = new DateOnly(2026, 12, 12);
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Omitida antes",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [12]),
                cancellationToken,
                autoConfirm: true);

            await OccurrenceTestData.Skip(_fixture, rule, dueDate, cancellationToken);

            // Act
            await _processor.ProcessAll(dueDate, cancellationToken);

            // Assert
            var occurrence = Assert.Single(await GetOccurrences(rule.Id, cancellationToken));
            Assert.Equal(OccurrenceStatus.Skipped, occurrence.Status);
            Assert.Null(occurrence.TransactionId);
            Assert.False(occurrence.AutoConfirmFailed);
        }

        [Fact]
        public async Task ProcessAll_OnTheDueDateOfOneConfirmedInAdvance_KeepsTheManualPayment()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 12 con confirmación automática, confirmada a mano por adelantado el 10/12
            var dueDate = new DateOnly(2026, 12, 12);
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Pagada antes",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [12]),
                cancellationToken,
                autoConfirm: true);

            var transactionId = await OccurrenceTestData.Confirm(_fixture, rule, dueDate, cancellationToken);

            // Act
            await _processor.ProcessAll(dueDate, cancellationToken);

            // Assert: el pago a mano sigue siendo el único
            var occurrence = Assert.Single(await GetOccurrences(rule.Id, cancellationToken));
            Assert.Equal(OccurrenceStatus.Confirmed, occurrence.Status);
            Assert.Equal(OccurrenceConfirmedBy.Manual, occurrence.ConfirmedBy);
            Assert.Equal(transactionId, occurrence.TransactionId);
            Assert.Equal(1, await _fixture.SmartPocketContext.Query<Transaction>()
                .CountAsync(x => x.AccountId == rule.AccountId, cancellationToken));
        }

        private async Task<RecurringTransaction> AddRule(
            string description,
            RecurrencePattern pattern,
            DateOnly generatesFrom,
            CancellationToken cancellationToken,
            bool autoConfirm = false)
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

            var rule = new RecurringTransaction(account.Id, category.Id, description, 25000, pattern, generatesFrom, autoConfirm);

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
