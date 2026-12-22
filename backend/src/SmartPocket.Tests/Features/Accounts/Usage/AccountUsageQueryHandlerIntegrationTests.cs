using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Domain.Transfers;
using SmartPocket.Features.Accounts.Usage;
using SmartPocket.SharedKernel.Entities;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.Accounts.Usage
{
    [IntegrationTest]
    public class AccountUsageQueryHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private static readonly DateOnly Date = new(2026, 12, 1);

        private readonly IntegrationTestFixture _fixture;
        private readonly AccountUsageQueryHandler _handler;

        public AccountUsageQueryHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
            _handler = new AccountUsageQueryHandler(fixture.SmartPocketContext);
        }

        [Fact]
        public async Task TryGet_WithOnlyInitialBalance_IsNotInUse()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: el saldo inicial es un ajuste del sistema, que se elimina con la cuenta
            var account = await RecurringTestData.AddAccount(_fixture, "Solo saldo inicial", cancellationToken);
            await Save(Transaction.CreateAsSystemAdjustment(account.Id, 1000, "Initial balance"), cancellationToken);

            // Act
            var usage = await _handler.TryGet(account.Id, cancellationToken);

            // Assert
            Assert.NotNull(usage);
            Assert.False(usage.IsInUse);
        }

        [Fact]
        public async Task TryGet_WithManualTransactionAndTransfer_CountsBoth()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await RecurringTestData.AddAccount(_fixture, "Con movimientos", cancellationToken);
            var other = await RecurringTestData.AddAccount(_fixture, "Destino", cancellationToken);
            var category = await RecurringTestData.AddCategory(_fixture, "Categoría de movimientos", cancellationToken);

            await Save(Transaction.CreateAsManualEntry(account.Id, category.Id, 100, Date, false, "Supermercado"), cancellationToken);
            await Save(new Transfer(account.Id, other.Id, 50, Date, "A efectivo"), cancellationToken);

            // Act
            var usage = await _handler.TryGet(account.Id, cancellationToken);

            // Assert
            Assert.NotNull(usage);
            Assert.Equal(2, usage.TransactionCount);
            Assert.True(usage.IsInUse);
        }

        [Fact]
        public async Task TryGet_WithDeletedTransaction_IsNotInUse()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await RecurringTestData.AddAccount(_fixture, "Movimiento eliminado", cancellationToken);
            var category = await RecurringTestData.AddCategory(_fixture, "Categoría eliminada", cancellationToken);
            var transaction = Transaction.CreateAsManualEntry(account.Id, category.Id, 100, Date, false, "Borrado");
            await Save(transaction, cancellationToken);

            _fixture.SmartPocketContext.DeleteEntity(transaction);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            // Act
            var usage = await _handler.TryGet(account.Id, cancellationToken);

            // Assert
            Assert.NotNull(usage);
            Assert.False(usage.IsInUse);
        }

        [Fact]
        public async Task TryGet_WithRule_CountsRule()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Regla de la cuenta",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2027, 1, 1), DaysOfMonth: [5]),
                cancellationToken);

            // Act
            var usage = await _handler.TryGet(rule.AccountId, cancellationToken);

            // Assert
            Assert.NotNull(usage);
            Assert.Equal(1, usage.RecurringTransactionCount);
            Assert.Equal(0, usage.OccurrenceCount);
        }

        [Fact]
        public async Task TryGet_WithOccurrencesOfRuleThatNowUsesOtherAccount_CountsOccurrences()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: el 05/11 y el 05/12 se guardaron con la cuenta vieja y después la regla cambió de cuenta
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Regla que cambió de cuenta",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]),
                cancellationToken);
            var oldAccountId = rule.AccountId;
            var newAccount = await RecurringTestData.AddAccount(_fixture, "Cuenta nueva de la regla", cancellationToken);

            rule.Update(newAccount.Id, rule.CategoryId, rule.Description, rule.PlannedAmount,
                rule.GetPattern(), rule.GeneratesFrom, rule.AutoConfirm);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            // Act
            var usage = await _handler.TryGet(oldAccountId, cancellationToken);

            // Assert
            Assert.NotNull(usage);
            Assert.Equal(0, usage.RecurringTransactionCount);
            Assert.Equal(2, usage.OccurrenceCount);
            Assert.True(usage.IsInUse);
        }

        [Fact]
        public async Task TryGet_WithDeletedRule_IsNotInUse()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: la regla eliminada oculta sus ocurrencias; sus pagos se eliminan con ella
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Regla eliminada de la cuenta",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]),
                cancellationToken);
            await OccurrenceTestData.DeleteRule(_fixture, rule, cancellationToken, deleteTransactions: true);

            // Act
            var usage = await _handler.TryGet(rule.AccountId, cancellationToken);

            // Assert
            Assert.NotNull(usage);
            Assert.False(usage.IsInUse);
        }

        [Fact]
        public async Task TryGet_WhenAccountDoesNotExist_ReturnsNull()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Act
            var usage = await _handler.TryGet(999_999, cancellationToken);

            // Assert
            Assert.Null(usage);
        }

        private async Task Save<T>(T entity, CancellationToken cancellationToken) where T : BaseEntity
        {
            _fixture.SmartPocketContext.AddEntity(entity);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);
        }
    }
}
