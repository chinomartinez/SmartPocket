using SmartPocket.Domain;
using SmartPocket.Domain.CreditCards;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Categories.Usage;
using SmartPocket.SharedKernel.Entities;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.Categories.Usage
{
    [IntegrationTest]
    public class CategoryUsageQueryHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private static readonly DateOnly Date = new(2026, 12, 1);

        private readonly IntegrationTestFixture _fixture;
        private readonly CategoryUsageQueryHandler _handler;

        public CategoryUsageQueryHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;
            _handler = new CategoryUsageQueryHandler(fixture.SmartPocketContext);
        }

        [Fact]
        public async Task TryGet_WithoutReferences_IsNotInUse()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var category = await RecurringTestData.AddCategory(_fixture, "Sin uso", cancellationToken);

            // Act
            var usage = await _handler.TryGet(category.Id, cancellationToken);

            // Assert
            Assert.NotNull(usage);
            Assert.False(usage.IsInUse);
        }

        [Fact]
        public async Task TryGet_WithTransactionAndRule_CountsBoth()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await RecurringTestData.AddAccount(_fixture, "Cuenta de la categoría", cancellationToken);
            var category = await RecurringTestData.AddCategory(_fixture, "Con movimientos y regla", cancellationToken);

            await Save(Transaction.CreateAsManualEntry(account.Id, category.Id, 100, Date, false, "Supermercado"), cancellationToken);
            await Save(new RecurringTransaction(account.Id, category.Id, "Regla de la categoría", 10,
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2027, 1, 1), DaysOfMonth: [5]),
                new DateOnly(2027, 1, 1)), cancellationToken);

            // Act
            var usage = await _handler.TryGet(category.Id, cancellationToken);

            // Assert
            Assert.NotNull(usage);
            Assert.Equal(1, usage.TransactionCount);
            Assert.Equal(1, usage.RecurringTransactionCount);
            Assert.True(usage.IsInUse);
        }

        [Fact]
        public async Task TryGet_WithOccurrencesOfRuleThatNowUsesOtherCategory_CountsOccurrences()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: el 05/11 y el 05/12 se guardaron con la categoría vieja y después la regla cambió de categoría
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Regla que cambió de categoría",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]),
                cancellationToken);
            var oldCategoryId = rule.CategoryId;
            var newCategory = await RecurringTestData.AddCategory(_fixture, "Categoría nueva de la regla", cancellationToken);

            rule.Update(rule.AccountId, newCategory.Id, rule.Description, rule.PlannedAmount,
                rule.GetPattern(), rule.GeneratesFrom, rule.AutoConfirm);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            // Act
            var usage = await _handler.TryGet(oldCategoryId, cancellationToken);

            // Assert
            Assert.NotNull(usage);
            Assert.Equal(0, usage.RecurringTransactionCount);
            Assert.Equal(2, usage.OccurrenceCount);
        }

        [Fact]
        public async Task TryGet_WithCreditCardPurchaseAndSubscription_CountsBoth()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var category = await RecurringTestData.AddCategory(_fixture, "Con tarjeta", cancellationToken);
            var creditCard = new CreditCard("Visa", new Icon("card", "#FFFFFF"), "ARS", 100000,
                new DayRange(20, 25), new DayRange(1, 5));
            await Save(creditCard, cancellationToken);

            await Save(new CreditCardPurchase(creditCard.Id, category.Id, "Heladera", Date, "ARS", 300000, 3), cancellationToken);
            await Save(new CreditCardSubscription(creditCard.Id, category.Id, "Streaming", Date, "ARS", 5000), cancellationToken);

            // Act
            var usage = await _handler.TryGet(category.Id, cancellationToken);

            // Assert
            Assert.NotNull(usage);
            Assert.Equal(1, usage.CreditCardPurchaseCount);
            Assert.Equal(1, usage.CreditCardSubscriptionCount);
            Assert.True(usage.IsInUse);
        }

        [Fact]
        public async Task TryGet_WithDeletedTransaction_IsNotInUse()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = await RecurringTestData.AddAccount(_fixture, "Cuenta de movimiento eliminado", cancellationToken);
            var category = await RecurringTestData.AddCategory(_fixture, "Movimiento eliminado", cancellationToken);
            var transaction = Transaction.CreateAsManualEntry(account.Id, category.Id, 100, Date, false, "Borrado");
            await Save(transaction, cancellationToken);

            _fixture.SmartPocketContext.DeleteEntity(transaction);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            // Act
            var usage = await _handler.TryGet(category.Id, cancellationToken);

            // Assert
            Assert.NotNull(usage);
            Assert.False(usage.IsInUse);
        }

        [Fact]
        public async Task TryGet_WithDeletedRule_IsNotInUse()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: la regla eliminada oculta sus ocurrencias; sus pagos se eliminan con ella
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Regla eliminada de la categoría",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]),
                cancellationToken);
            await OccurrenceTestData.DeleteRule(_fixture, rule, cancellationToken, deleteTransactions: true);

            // Act
            var usage = await _handler.TryGet(rule.CategoryId, cancellationToken);

            // Assert
            Assert.NotNull(usage);
            Assert.False(usage.IsInUse);
        }

        [Fact]
        public async Task TryGet_WithDeletedCreditCardPurchaseAndSubscription_IsNotInUse()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var context = _fixture.SmartPocketContext;
            var category = await RecurringTestData.AddCategory(_fixture, "Tarjeta eliminada", cancellationToken);
            var creditCard = new CreditCard("Master", new Icon("card", "#FFFFFF"), "ARS", 100000,
                new DayRange(20, 25), new DayRange(1, 5));
            await Save(creditCard, cancellationToken);

            var purchase = new CreditCardPurchase(creditCard.Id, category.Id, "Televisor", Date, "ARS", 200000, 2);
            var subscription = new CreditCardSubscription(creditCard.Id, category.Id, "Música", Date, "ARS", 3000);
            await Save(purchase, cancellationToken);
            await Save(subscription, cancellationToken);

            context.DeleteEntity(purchase);
            context.DeleteEntity(subscription);
            await context.SaveChangesAsync(cancellationToken);

            // Act
            var usage = await _handler.TryGet(category.Id, cancellationToken);

            // Assert
            Assert.NotNull(usage);
            Assert.False(usage.IsInUse);
        }

        [Fact]
        public async Task TryGet_WhenCategoryDoesNotExist_ReturnsNull()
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
