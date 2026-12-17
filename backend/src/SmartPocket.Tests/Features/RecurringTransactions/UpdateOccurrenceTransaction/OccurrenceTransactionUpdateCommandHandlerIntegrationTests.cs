using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.UpdateOccurrenceTransaction;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.RecurringTransactions.UpdateOccurrenceTransaction
{
    [IntegrationTest]
    public class OccurrenceTransactionUpdateCommandHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private static readonly DateOnly Today = RecurringTestData.Today;

        private readonly IntegrationTestFixture _fixture;
        private readonly OccurrenceTransactionUpdateCommandHandler _handler;

        public OccurrenceTransactionUpdateCommandHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;

            var userClock = TestUserClock.At(RecurringTestData.Now);
            _handler = new OccurrenceTransactionUpdateCommandHandler(
                fixture.SmartPocketContext,
                new OccurrenceTransactionUpdateCommandValidator(fixture.SmartPocketContext, userClock));
        }

        [Fact]
        public async Task Update_WhenConfirmed_UpdatesTheTransactionAndKeepsTheCopyAndTheDueDate()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 10, confirmada a mano con 26000; se corrige con otra cuenta y
            // otra categoría de gasto
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Alquiler editado",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [10]),
                cancellationToken);

            var transactionId = await OccurrenceTestData.Confirm(_fixture, rule, Today, cancellationToken);

            var account = await RecurringTestData.AddAccount(_fixture, "Otra cuenta alquiler", cancellationToken);
            var category = await RecurringTestData.AddCategory(_fixture, "Otra categoría alquiler", cancellationToken);

            var command = new OccurrenceTransactionUpdateCommand
            {
                RecurringTransactionId = rule.Id,
                DueDate = Today,
                Amount = 27500,
                PaymentDate = new DateOnly(2026, 12, 8),
                AccountId = account.Id,
                CategoryId = category.Id,
                Description = "Alquiler diciembre corregido",
            };

            // Act
            var result = await _handler.Update(command, cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            Assert.Equal(OccurrenceStatus.Confirmed, occurrence.Status);
            Assert.Equal(transactionId, occurrence.TransactionId);

            var transaction = await GetTransaction(transactionId, cancellationToken);
            Assert.Equal(TransactionSourceType.RecurringTransaction, transaction.TransactionSourceId);
            Assert.Equal(27500, transaction.Amount);
            Assert.Equal(new DateOnly(2026, 12, 8), transaction.EffectiveDate);
            Assert.Equal(account.Id, transaction.AccountId);
            Assert.Equal(category.Id, transaction.CategoryId);
            Assert.Equal("Alquiler diciembre corregido", transaction.Description);
            Assert.False(transaction.IsIncome);

            // La copia de la plantilla y el vencimiento no cambian (H25)
            Assert.Equal(Today, occurrence.DueDate);
            Assert.Equal(rule.AccountId, occurrence.AccountId);
            Assert.Equal(rule.CategoryId, occurrence.CategoryId);
            Assert.Equal("Alquiler editado", occurrence.Description);
            Assert.Equal(25000, occurrence.PlannedAmount);
        }

        [Fact]
        public async Task Update_WhenConfirmedAutomatically_LeavesItConfirmedManually()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: vence hoy con confirmación automática: se confirmó sola con 25000
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Netflix editado",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [10]),
                cancellationToken,
                autoConfirm: true);

            var command = ValidCommand(rule, Today);
            command.Amount = 25500;

            // Act
            var result = await _handler.Update(command, cancellationToken);

            // Assert: el usuario ya la revisó, así que deja de tener el sello "Confirmada automáticamente"
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            Assert.Equal(OccurrenceStatus.Confirmed, occurrence.Status);
            Assert.Equal(OccurrenceConfirmedBy.Manual, occurrence.ConfirmedBy);
            Assert.Equal(25500, (await GetTransaction(occurrence.TransactionId!.Value, cancellationToken)).Amount);
        }

        [Theory]
        [InlineData("Pendiente")]
        [InlineData("Omitida")]
        [InlineData("Programada")]
        public async Task Update_WhenNotConfirmed_ReturnsTheErrorOnTheDueDateAndChangesNothing(string scenario)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 10; el 10/12 está Pendiente y el 10/01 es una Programada (sin fila)
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                $"Sin confirmar {scenario}",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [10]),
                cancellationToken);

            var dueDate = scenario == "Programada" ? new DateOnly(2027, 1, 10) : Today;

            if (scenario == "Omitida")
                await OccurrenceTestData.Skip(_fixture, rule, Today, cancellationToken);

            var before = await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken);

            // Act
            var result = await _handler.Update(ValidCommand(rule, dueDate), cancellationToken);

            // Assert
            var error = Assert.Single(result);
            Assert.Equal(nameof(OccurrenceTransactionUpdateCommand.DueDate), error.PropertyName);

            var after = await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken);
            Assert.Equal(
                before.Select(x => (x.DueDate, x.Status, x.TransactionId)),
                after.Select(x => (x.DueDate, x.Status, x.TransactionId)));
        }

        [Theory]
        [InlineData("monto cero", nameof(OccurrenceTransactionUpdateCommand.Amount))]
        [InlineData("monto negativo", nameof(OccurrenceTransactionUpdateCommand.Amount))]
        [InlineData("fecha de pago mañana", nameof(OccurrenceTransactionUpdateCommand.PaymentDate))]
        [InlineData("sin fecha de pago", nameof(OccurrenceTransactionUpdateCommand.PaymentDate))]
        [InlineData("cuenta inexistente", nameof(OccurrenceTransactionUpdateCommand.AccountId))]
        [InlineData("categoría inexistente", nameof(OccurrenceTransactionUpdateCommand.CategoryId))]
        [InlineData("sin descripción", nameof(OccurrenceTransactionUpdateCommand.Description))]
        [InlineData("descripción de 301 caracteres", nameof(OccurrenceTransactionUpdateCommand.Description))]
        [InlineData("regla inexistente", nameof(OccurrenceTransactionUpdateCommand.RecurringTransactionId))]
        public async Task Update_WithInvalidData_ReturnsTheErrorOnTheFieldAndKeepsTheTransaction(
            string scenario,
            string expectedProperty)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: confirmada a mano con 26000
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                $"Edición inválida {scenario}",
                new RecurrencePattern(RecurrenceFrequency.Once, Today),
                cancellationToken);

            var transactionId = await OccurrenceTestData.Confirm(_fixture, rule, Today, cancellationToken);

            var command = ValidCommand(rule, Today);

            switch (scenario)
            {
                case "monto cero": command.Amount = 0; break;
                case "monto negativo": command.Amount = -1; break;
                case "fecha de pago mañana": command.PaymentDate = Today.AddDays(1); break;
                case "sin fecha de pago": command.PaymentDate = default; break;
                case "cuenta inexistente": command.AccountId = 999999; break;
                case "categoría inexistente": command.CategoryId = 999999; break;
                case "sin descripción": command.Description = " "; break;
                case "descripción de 301 caracteres": command.Description = new string('a', 301); break;
                case "regla inexistente": command.RecurringTransactionId = 999999; break;
                default: throw new ArgumentOutOfRangeException(nameof(scenario));
            }

            // Act
            var result = await _handler.Update(command, cancellationToken);

            // Assert
            var error = Assert.Single(result);
            Assert.Equal(expectedProperty, error.PropertyName);
            Assert.Equal(26000, (await GetTransaction(transactionId, cancellationToken)).Amount);
        }

        [Fact]
        public async Task Update_WithACategoryOfTheOtherType_ReturnsTheErrorOnTheCategory()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: regla de gasto confirmada; se elige una categoría de ingreso (H26)
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Gimnasio editado",
                new RecurrencePattern(RecurrenceFrequency.Once, Today),
                cancellationToken);

            var transactionId = await OccurrenceTestData.Confirm(_fixture, rule, Today, cancellationToken);
            var income = await AddCategory("Ingreso para gimnasio editado", isIncome: true, cancellationToken);

            var command = ValidCommand(rule, Today);
            command.CategoryId = income.Id;

            // Act
            var result = await _handler.Update(command, cancellationToken);

            // Assert
            var error = Assert.Single(result);
            Assert.Equal(nameof(OccurrenceTransactionUpdateCommand.CategoryId), error.PropertyName);

            var transaction = await GetTransaction(transactionId, cancellationToken);
            Assert.Equal(rule.CategoryId, transaction.CategoryId);
            Assert.False(transaction.IsIncome);
        }

        private async Task<Category> AddCategory(string name, bool isIncome, CancellationToken cancellationToken)
        {
            var category = new Category(name, new Icon("home", "#FFFFFF"), isIncome);

            _fixture.SmartPocketContext.AddEntity(category);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            return category;
        }

        private static OccurrenceTransactionUpdateCommand ValidCommand(RecurringTransaction rule, DateOnly dueDate)
        {
            return new OccurrenceTransactionUpdateCommand
            {
                RecurringTransactionId = rule.Id,
                DueDate = dueDate,
                Amount = 25000,
                PaymentDate = Today,
                AccountId = rule.AccountId,
                CategoryId = rule.CategoryId,
                Description = rule.Description,
            };
        }

        private async Task<Transaction> GetTransaction(int transactionId, CancellationToken cancellationToken)
        {
            _fixture.SmartPocketContext.DiscardAllChanges();

            return await _fixture.SmartPocketContext.Query<Transaction>()
                .AsNoTracking()
                .SingleAsync(x => x.Id == transactionId, cancellationToken);
        }
    }
}
