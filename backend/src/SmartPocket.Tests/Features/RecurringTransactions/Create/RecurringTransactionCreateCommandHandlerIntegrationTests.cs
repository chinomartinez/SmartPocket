using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.Create;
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
                IsIncome = false,
                Description = "Alquiler integración",
                PlannedAmount = 150000,
                FirstDueDate = new DateOnly(2030, 12, 16),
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
                    x.FirstDueDate,
                    x.DayOfMonth,
                })
                .FirstAsync(cancellationToken);

            Assert.Equal(command.AccountId, persisted.AccountId);
            Assert.Equal(command.CategoryId, persisted.CategoryId);
            Assert.Equal(command.Description, persisted.Description);
            Assert.Equal(command.PlannedAmount, persisted.PlannedAmount);
            Assert.Equal(command.FirstDueDate, persisted.FirstDueDate);
            Assert.Equal(16, persisted.DayOfMonth);
        }
    }
}
