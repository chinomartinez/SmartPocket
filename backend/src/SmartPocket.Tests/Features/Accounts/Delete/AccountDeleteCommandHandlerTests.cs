using NSubstitute;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Accounts.Delete;
using SmartPocket.Features.Accounts.Usage;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.Accounts.Delete
{
    public class AccountDeleteCommandHandlerTests
    {
        [Fact]
        public async Task SoftDelete_WhenAccountIsInUse_ReturnsErrorWithoutDeleting()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var account = AccountTestData.Create(id: 7, name: "Banco");
            var context = new FakeSmartPocketContext().With(account);
            var usage = Substitute.For<IAccountUsageQueryHandler>();
            usage.TryGet(account.Id, Arg.Any<CancellationToken>())
                .Returns(new AccountUsageDTO { TransactionCount = 3 });

            var handler = new AccountDeleteCommandHandler(context, usage);

            // Act
            var result = await handler.SoftDelete(account.Id, cancellationToken);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal("La cuenta \"Banco\" está en uso y no se puede eliminar.", result.Error.Message);
            Assert.Single(context.Saved<Account>());
        }

        [Fact]
        public async Task SoftDelete_WhenAccountIsNotInUse_DeletesAccountAndItsAdjustments()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: el saldo inicial es un ajuste del sistema, que no cuenta como uso
            var account = AccountTestData.Create(id: 7);
            var adjustment = Transaction.CreateAsSystemAdjustment(account.Id, 1000, "Initial balance");
            var otherAccountAdjustment = Transaction.CreateAsSystemAdjustment(8, 500, "Initial balance");
            var context = new FakeSmartPocketContext()
                .With(account)
                .With(adjustment, otherAccountAdjustment);
            var usage = Substitute.For<IAccountUsageQueryHandler>();
            usage.TryGet(account.Id, Arg.Any<CancellationToken>())
                .Returns(new AccountUsageDTO());

            var handler = new AccountDeleteCommandHandler(context, usage);

            // Act
            var result = await handler.SoftDelete(account.Id, cancellationToken);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Empty(context.Saved<Account>());
            Assert.Equal([otherAccountAdjustment], context.Saved<Transaction>());
        }

        [Fact]
        public async Task SoftDelete_WhenAccountDoesNotExist_ReturnsError()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var context = new FakeSmartPocketContext();
            var usage = Substitute.For<IAccountUsageQueryHandler>();
            var handler = new AccountDeleteCommandHandler(context, usage);

            // Act
            var result = await handler.SoftDelete(99, cancellationToken);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal("Cuenta con ID 99 no encontrada.", result.Error.Message);
        }
    }
}
