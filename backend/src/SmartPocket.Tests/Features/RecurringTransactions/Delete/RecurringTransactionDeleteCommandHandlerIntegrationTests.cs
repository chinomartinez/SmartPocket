using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.Delete;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.RecurringTransactions.Delete
{
    [IntegrationTest]
    public class RecurringTransactionDeleteCommandHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private readonly IntegrationTestFixture _fixture;
        private readonly RecurringTransactionDeleteCommandHandler _handler;

        public RecurringTransactionDeleteCommandHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;

            var context = fixture.SmartPocketContext;
            _handler = new RecurringTransactionDeleteCommandHandler(
                context,
                new RecurringTransactionDeleteCommandValidator(context));
        }

        [Fact]
        public async Task Delete_WithoutPayments_DeletesTheRuleAndHidesItsOverdue()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 5 desde el 01/11; el 05/11 y el 05/12 son Vencidas
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Expensas eliminar",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]),
                cancellationToken);

            // Como en una petición nueva: nada de lo preparado queda en memoria
            _fixture.SmartPocketContext.DiscardAllChanges();

            var command = new RecurringTransactionDeleteCommand { RecurringTransactionId = rule.Id };

            // Act
            var result = await _handler.Delete(command, cancellationToken);

            // Assert: la regla y sus ocurrencias ya no se ven
            Assert.True(result.IsEmpty);

            _fixture.SmartPocketContext.DiscardAllChanges();
            Assert.False(await _fixture.SmartPocketContext.Query<RecurringTransaction>()
                .AnyAsync(x => x.Id == rule.Id, cancellationToken));
            Assert.Empty(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));

            // La regla queda con soft delete y las ocurrencias, guardadas (ocultas con su regla)
            var deleted = await _fixture.SmartPocketContext.Query<RecurringTransaction>()
                .IgnoreQueryFilters()
                .AsNoTracking()
                .SingleAsync(x => x.Id == rule.Id, cancellationToken);
            Assert.True(deleted.IsDeleted);
            Assert.Equal(2, (await GetOccurrencesIncludingHidden(rule.Id, cancellationToken)).Count);
        }

        [Fact]
        public async Task Delete_KeepingThePayments_TurnsThemIntoManualTransactionsAndKeepsTheBalance()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 5 desde el 01/11; el 05/11 se pagó y el 05/12 está vencido
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Gimnasio conservar pagos",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]),
                cancellationToken);

            var transactionId = await OccurrenceTestData.Confirm(_fixture, rule, new DateOnly(2026, 11, 5), cancellationToken);
            var balanceBefore = await GetBalance(rule.AccountId, cancellationToken);

            var command = new RecurringTransactionDeleteCommand
            {
                RecurringTransactionId = rule.Id,
                DeleteTransactions = false,
            };

            // Act
            var result = await _handler.Delete(command, cancellationToken);

            // Assert: el pago queda como transacción manual, con sus datos, y el saldo no cambia
            Assert.True(result.IsEmpty);

            var transaction = await OccurrenceTestData.FindTransactionIncludingDeleted(_fixture, transactionId, cancellationToken);
            Assert.NotNull(transaction);
            Assert.False(transaction.IsDeleted);
            Assert.Equal(TransactionSourceType.ManualEntry, transaction.TransactionSourceId);
            Assert.Equal(26000, transaction.Amount);
            Assert.Equal(balanceBefore, await GetBalance(rule.AccountId, cancellationToken));

            // Las ocurrencias se ocultan con la regla; la del pago conserva de dónde vino
            Assert.Empty(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            var hidden = await GetOccurrencesIncludingHidden(rule.Id, cancellationToken);
            Assert.Equal(transactionId, hidden.Single(x => x.DueDate == new DateOnly(2026, 11, 5)).TransactionId);
        }

        [Fact]
        public async Task Delete_DeletingThePayments_DeletesThemAndTheBalanceGoesBack()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 5 desde el 01/11; el 05/11 se pagó (26000) y el 05/12 está vencido
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Club eliminar pagos",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]),
                cancellationToken);

            var transactionId = await OccurrenceTestData.Confirm(_fixture, rule, new DateOnly(2026, 11, 5), cancellationToken);
            var balanceBefore = await GetBalance(rule.AccountId, cancellationToken);

            var command = new RecurringTransactionDeleteCommand
            {
                RecurringTransactionId = rule.Id,
                DeleteTransactions = true,
            };

            // Act
            var result = await _handler.Delete(command, cancellationToken);

            // Assert: el pago queda con soft delete y el gasto deja de restar en la cuenta
            Assert.True(result.IsEmpty);

            var transaction = await OccurrenceTestData.FindTransactionIncludingDeleted(_fixture, transactionId, cancellationToken);
            Assert.True(transaction!.IsDeleted);
            Assert.Equal(balanceBefore + 26000, await GetBalance(rule.AccountId, cancellationToken));

            // Las ocurrencias se ocultan con la regla; la del pago sigue apuntando al pago eliminado
            Assert.Empty(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            var hidden = await GetOccurrencesIncludingHidden(rule.Id, cancellationToken);
            Assert.Equal(transactionId, hidden.Single(x => x.DueDate == new DateOnly(2026, 11, 5)).TransactionId);
        }

        private async Task<decimal> GetBalance(int accountId, CancellationToken cancellationToken)
        {
            _fixture.SmartPocketContext.DiscardAllChanges();

            return await _fixture.SmartPocketContext.Query<Transaction>()
                .Where(x => x.AccountId == accountId)
                .SumAsync(x => x.SignedAmount, cancellationToken);
        }

        private async Task<List<RecurringTransactionOccurrence>> GetOccurrencesIncludingHidden(
            int ruleId,
            CancellationToken cancellationToken)
        {
            _fixture.SmartPocketContext.DiscardAllChanges();

            return await _fixture.SmartPocketContext.Query<RecurringTransactionOccurrence>()
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x => x.RecurringTransactionId == ruleId)
                .OrderBy(x => x.DueDate)
                .ToListAsync(cancellationToken);
        }
    }
}
