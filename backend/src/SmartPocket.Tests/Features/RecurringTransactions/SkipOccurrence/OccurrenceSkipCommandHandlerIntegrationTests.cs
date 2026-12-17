using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.RecurringTransactions.SkipOccurrence;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.RecurringTransactions.SkipOccurrence
{
    [IntegrationTest]
    public class OccurrenceSkipCommandHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private static readonly DateOnly Today = RecurringTestData.Today;

        private readonly IntegrationTestFixture _fixture;
        private readonly OccurrenceSkipCommandHandler _handler;

        public OccurrenceSkipCommandHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;

            _handler = new OccurrenceSkipCommandHandler(
                fixture.SmartPocketContext,
                new OccurrenceSkipCommandValidator(fixture.SmartPocketContext),
                TestUserClock.At(RecurringTestData.Now));
        }

        [Fact]
        public async Task Skip_WhenPendingOfToday_LeavesItSkippedWithoutTransaction()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 10, ya guardada como Pendiente
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Alquiler",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [10]),
                cancellationToken);

            // Act
            var result = await _handler.Skip(Command(rule, Today), cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            Assert.Equal(OccurrenceStatus.Skipped, occurrence.Status);
            Assert.Null(occurrence.TransactionId);
            Assert.Null(occurrence.ConfirmedBy);
            Assert.Equal("Alquiler", occurrence.Description);
            Assert.Equal(25000, occurrence.PlannedAmount);
        }

        [Fact]
        public async Task Skip_WhenScheduledInAdvance_StoresItSkippedWithTheTemplateCopy()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 16; todavía no venció, así que no hay nada guardado
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Internet",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [16]),
                cancellationToken);

            // Act
            var result = await _handler.Skip(Command(rule, new DateOnly(2027, 1, 16)), cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            Assert.Equal(new DateOnly(2027, 1, 16), occurrence.DueDate);
            Assert.Equal(OccurrenceStatus.Skipped, occurrence.Status);
            Assert.Null(occurrence.TransactionId);
            Assert.Equal("Internet", occurrence.Description);
            Assert.Equal(25000, occurrence.PlannedAmount);
            Assert.Equal(rule.AccountId, occurrence.AccountId);
            Assert.Equal(rule.CategoryId, occurrence.CategoryId);
        }

        [Fact]
        public async Task Skip_WhenConfirmed_DeletesTheTransactionAndLeavesItSkipped()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: vence hoy y ya está confirmada a mano (C5)
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Seguro",
                new RecurrencePattern(RecurrenceFrequency.Once, Today),
                cancellationToken);

            var transactionId = await OccurrenceTestData.Confirm(_fixture, rule, Today, cancellationToken);

            // Act
            var result = await _handler.Skip(Command(rule, Today), cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            Assert.Equal(OccurrenceStatus.Skipped, occurrence.Status);
            Assert.Null(occurrence.TransactionId);
            Assert.Null(occurrence.ConfirmedBy);

            // Soft delete: el pago deja de contar para el saldo
            var transaction = await OccurrenceTestData.FindTransactionIncludingDeleted(_fixture, transactionId, cancellationToken);
            Assert.NotNull(transaction);
            Assert.True(transaction.IsDeleted);
        }

        [Fact]
        public async Task Skip_WhenOverdue_LeavesItSkippedAndTheOthersPending()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: diaria desde el 08/12; el 08, 09 y 10 están guardadas como Pendientes
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Diario",
                new RecurrencePattern(RecurrenceFrequency.Daily, new DateOnly(2026, 12, 8)),
                cancellationToken);

            // Act
            var result = await _handler.Skip(Command(rule, new DateOnly(2026, 12, 8)), cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);
            Assert.Equal(
                [
                    (new DateOnly(2026, 12, 8), OccurrenceStatus.Skipped),
                    (new DateOnly(2026, 12, 9), OccurrenceStatus.Pending),
                    (Today, OccurrenceStatus.Pending),
                ],
                (await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken)).Select(x => (x.DueDate, x.Status)));
        }

        [Theory]
        [InlineData("regla inexistente", nameof(OccurrenceSkipCommand.RecurringTransactionId))]
        [InlineData("fecha que no está en la regla", nameof(OccurrenceSkipCommand.DueDate))]
        [InlineData("fecha pasada sin guardar (el hueco)", nameof(OccurrenceSkipCommand.DueDate))]
        [InlineData("ya omitida", nameof(OccurrenceSkipCommand.DueDate))]
        public async Task Skip_WithInvalidData_ReturnsTheErrorOnTheFieldAndChangesNothing(
            string scenario,
            string expectedProperty)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 10, "Comienza el" 01/11 pero genera desde el 01/12:
            // el 10/11 es del hueco y no está guardado; el 10/12 está Pendiente
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                $"Inválida {scenario}",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [10]),
                cancellationToken,
                generatesFrom: new DateOnly(2026, 12, 1));

            var command = Command(rule, Today);
            var expectedStatus = OccurrenceStatus.Pending;

            switch (scenario)
            {
                case "regla inexistente": command.RecurringTransactionId = 999999; break;
                case "fecha que no está en la regla": command.DueDate = new DateOnly(2027, 1, 11); break;
                case "fecha pasada sin guardar (el hueco)": command.DueDate = new DateOnly(2026, 11, 10); break;
                case "ya omitida":
                    Assert.True((await _handler.Skip(Command(rule, Today), cancellationToken)).IsEmpty);
                    expectedStatus = OccurrenceStatus.Skipped;
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(scenario));
            }

            // Act
            var result = await _handler.Skip(command, cancellationToken);

            // Assert
            var error = Assert.Single(result);
            Assert.Equal(expectedProperty, error.PropertyName);

            var occurrence = Assert.Single(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            Assert.Equal((Today, expectedStatus), (occurrence.DueDate, occurrence.Status));
        }

        [Fact]
        public async Task Skip_WhenOverdueWithTheAutoConfirmFailedMark_RemovesTheMark()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 8 con confirmación automática, procesada tarde (el 10/12): Vencida con la marca
            var dueDate = new DateOnly(2026, 12, 8);
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Marcada a omitir",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [8]),
                cancellationToken,
                autoConfirm: true);

            // Act
            var result = await _handler.Skip(Command(rule, dueDate), cancellationToken);

            // Assert: ya la resolvió el usuario
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            Assert.Equal(OccurrenceStatus.Skipped, occurrence.Status);
            Assert.False(occurrence.AutoConfirmFailed);
        }

        private static OccurrenceSkipCommand Command(RecurringTransaction rule, DateOnly dueDate)
        {
            return new OccurrenceSkipCommand
            {
                RecurringTransactionId = rule.Id,
                DueDate = dueDate,
            };
        }
    }
}
