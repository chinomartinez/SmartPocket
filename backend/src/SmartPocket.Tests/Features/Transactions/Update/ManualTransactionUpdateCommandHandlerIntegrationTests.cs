using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Transactions.Update;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.Transactions.Update
{
    [IntegrationTest]
    public class ManualTransactionUpdateCommandHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private readonly IntegrationTestFixture _fixture;
        private readonly ManualTransactionUpdateCommandHandler _handler;

        public ManualTransactionUpdateCommandHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
            _handler = fixture.GetHandler<ManualTransactionUpdateCommandHandler>();
        }

        [Fact]
        public async Task Update_WhenTheTransactionIsNotManual_IsRejectedAndNothingChanges()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await RecurringTestData.AddAccount(_fixture, "Cuenta editar bloqueada", cancellationToken);
            var category = await RecurringTestData.AddCategory(_fixture, "Categoría editar bloqueada", cancellationToken);
            var (_, transaction) = await RecurringTestData.AddConfirmedOccurrence(
                _fixture, account, category, "Netflix", cancellationToken);

            var command = UpdateCommand(transaction.Id, account.Id, category.Id);

            // Act
            var result = await _handler.Update(command, cancellationToken);

            // Assert
            Assert.Single(result);
            Assert.Equal(25000, (await GetTransaction(transaction.Id, cancellationToken)).Amount);
        }

        [Fact]
        public async Task Update_APaymentKeptWhenItsRuleWasDeleted_UpdatesIt()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: se pagó el 05/11 y se eliminó la regla conservando el pago
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Netflix editar conservado",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]),
                cancellationToken);

            var transactionId = await OccurrenceTestData.Confirm(_fixture, rule, new DateOnly(2026, 11, 5), cancellationToken);
            await OccurrenceTestData.DeleteRule(_fixture, rule, cancellationToken);

            var command = UpdateCommand(transactionId, rule.AccountId, rule.CategoryId);

            // Act
            var result = await _handler.Update(command, cancellationToken);

            // Assert: ya es una transacción manual y se edita desde Transacciones
            Assert.True(result.IsEmpty);
            Assert.Equal(30000, (await GetTransaction(transactionId, cancellationToken)).Amount);
        }

        private static ManualTransactionUpdateCommand UpdateCommand(int id, int accountId, int categoryId)
        {
            return new ManualTransactionUpdateCommand
            {
                Id = id,
                AccountId = accountId,
                CategoryId = categoryId,
                Amount = 30000,
                EffectiveDate = RecurringTestData.Today,
                Description = "Cambio desde Transacciones",
                IsIncome = false,
            };
        }

        private async Task<Transaction> GetTransaction(int id, CancellationToken cancellationToken)
        {
            _fixture.SmartPocketContext.DiscardAllChanges();

            return await _fixture.SmartPocketContext.Query<Transaction>()
                .AsNoTracking()
                .SingleAsync(x => x.Id == id, cancellationToken);
        }
    }
}
