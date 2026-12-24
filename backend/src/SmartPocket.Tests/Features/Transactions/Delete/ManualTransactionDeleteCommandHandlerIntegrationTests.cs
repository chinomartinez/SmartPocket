using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Transactions.Delete;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.Transactions.Delete
{
    [IntegrationTest]
    public class ManualTransactionDeleteCommandHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private readonly IntegrationTestFixture _fixture;
        private readonly ManualTransactionDeleteCommandHandler _handler;

        public ManualTransactionDeleteCommandHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
            _handler = fixture.GetHandler<ManualTransactionDeleteCommandHandler>();
        }

        [Fact]
        public async Task Delete_WhenTheTransactionIsNotManual_IsRejectedAndTheTransactionStays()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await RecurringTestData.AddAccount(_fixture, "Cuenta eliminar bloqueada", cancellationToken);
            var category = await RecurringTestData.AddCategory(_fixture, "Categoría eliminar bloqueada", cancellationToken);
            var (_, transaction) = await RecurringTestData.AddConfirmedOccurrence(
                _fixture, account, category, "Netflix", cancellationToken);

            // Act
            var result = await _handler.Delete(transaction.Id, cancellationToken);

            // Assert
            Assert.Single(result);
            Assert.True(await TransactionExists(transaction.Id, cancellationToken));
        }

        [Fact]
        public async Task Delete_APaymentKeptWhenItsRuleWasDeleted_DeletesIt()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: se pagó el 05/11 y se eliminó la regla conservando el pago
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Netflix eliminar conservado",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]),
                cancellationToken);

            var transactionId = await OccurrenceTestData.Confirm(_fixture, rule, new DateOnly(2026, 11, 5), cancellationToken);
            await OccurrenceTestData.DeleteRule(_fixture, rule, cancellationToken);

            // Act
            var result = await _handler.Delete(transactionId, cancellationToken);

            // Assert: ya es una transacción manual y se elimina desde Transacciones
            Assert.True(result.IsEmpty);
            Assert.False(await TransactionExists(transactionId, cancellationToken));
        }

        private async Task<bool> TransactionExists(int id, CancellationToken cancellationToken)
        {
            _fixture.SmartPocketContext.DiscardAllChanges();

            return await _fixture.SmartPocketContext.Query<Transaction>()
                .AnyAsync(x => x.Id == id, cancellationToken);
        }
    }
}
