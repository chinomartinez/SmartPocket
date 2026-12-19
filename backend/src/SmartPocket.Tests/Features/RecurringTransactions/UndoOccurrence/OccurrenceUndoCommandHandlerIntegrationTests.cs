using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.RecurringTransactions.UndoOccurrence;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.RecurringTransactions.UndoOccurrence
{
    [IntegrationTest]
    public class OccurrenceUndoCommandHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        private static readonly DateOnly Today = RecurringTestData.Today;

        private readonly IntegrationTestFixture _fixture;
        private readonly OccurrenceUndoCommandHandler _handler;

        public OccurrenceUndoCommandHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;

            _handler = new OccurrenceUndoCommandHandler(
                fixture.SmartPocketContext,
                new OccurrenceUndoCommandValidator(fixture.SmartPocketContext),
                TestUserClock.At(RecurringTestData.Now));
        }

        [Fact]
        public async Task Undo_WhenSkippedOfToday_LeavesItPendingWithItsCopy()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 10, guardada y omitida
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Alquiler",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [10]),
                cancellationToken);

            await OccurrenceTestData.Skip(_fixture, rule, Today, cancellationToken);

            // Act
            var result = await _handler.Undo(Command(rule, Today), cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            Assert.Equal(OccurrenceStatus.Pending, occurrence.Status);
            Assert.Null(occurrence.TransactionId);
            Assert.Null(occurrence.ConfirmedBy);
            Assert.Equal("Alquiler", occurrence.Description);
            Assert.Equal(25000, occurrence.PlannedAmount);
        }

        [Fact]
        public async Task Undo_WhenSkippedInAdvance_RemovesTheRowAndItIsScheduledAgain()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 16, omitida por adelantado
            var dueDate = new DateOnly(2027, 1, 16);
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Internet",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [16]),
                cancellationToken);

            await OccurrenceTestData.Skip(_fixture, rule, dueDate, cancellationToken);

            // Act
            var result = await _handler.Undo(Command(rule, dueDate), cancellationToken);

            // Assert: sin fila, la fecha vuelve a ser una Programada de la regla
            Assert.True(result.IsEmpty);
            Assert.Empty(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            Assert.True(rule.IsScheduled(dueDate, [], Today));
        }

        [Fact]
        public async Task Undo_WhenConfirmedOfToday_DeletesTheTransactionAndLeavesItPending()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: vence hoy y ya está confirmada a mano
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Seguro",
                new RecurrencePattern(RecurrenceFrequency.Once, Today),
                cancellationToken);

            var transactionId = await OccurrenceTestData.Confirm(_fixture, rule, Today, cancellationToken);

            // Act
            var result = await _handler.Undo(Command(rule, Today), cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            Assert.Equal(OccurrenceStatus.Pending, occurrence.Status);
            Assert.Null(occurrence.TransactionId);
            Assert.Null(occurrence.ConfirmedBy);
            Assert.Equal(25000, occurrence.PlannedAmount);

            // Soft delete: el pago deja de contar para el saldo
            var transaction = await OccurrenceTestData.FindTransactionIncludingDeleted(_fixture, transactionId, cancellationToken);
            Assert.NotNull(transaction);
            Assert.True(transaction.IsDeleted);
        }

        [Fact]
        public async Task Undo_WhenConfirmedInAdvance_DeletesTheTransactionAndTheRow()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 20, pagada por adelantado
            var dueDate = new DateOnly(2026, 12, 20);
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Gimnasio",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [20]),
                cancellationToken);

            var transactionId = await OccurrenceTestData.Confirm(_fixture, rule, dueDate, cancellationToken);

            // Act
            var result = await _handler.Undo(Command(rule, dueDate), cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);
            Assert.Empty(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            Assert.True(rule.IsScheduled(dueDate, [], Today));

            var transaction = await OccurrenceTestData.FindTransactionIncludingDeleted(_fixture, transactionId, cancellationToken);
            Assert.NotNull(transaction);
            Assert.True(transaction.IsDeleted);
        }

        [Fact]
        public async Task Undo_WhenOverdue_LeavesItPendingAndTheOthersAsTheyWere()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: diaria desde el 08/12; el 08, 09 y 10 están guardadas como Pendientes y el 08
            // se omitió
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Diario vencido",
                new RecurrencePattern(RecurrenceFrequency.Daily, new DateOnly(2026, 12, 8)),
                cancellationToken);

            await OccurrenceTestData.Skip(_fixture, rule, new DateOnly(2026, 12, 8), cancellationToken);

            // Act
            var result = await _handler.Undo(Command(rule, new DateOnly(2026, 12, 8)), cancellationToken);

            // Assert: vuelve a Pendiente; como ya pasó su fecha, en Próximos es una Vencida
            Assert.True(result.IsEmpty);
            Assert.Equal(
                [
                    (new DateOnly(2026, 12, 8), OccurrenceStatus.Pending),
                    (new DateOnly(2026, 12, 9), OccurrenceStatus.Pending),
                    (Today, OccurrenceStatus.Pending),
                ],
                (await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken)).Select(x => (x.DueDate, x.Status)));
        }

        [Fact]
        public async Task Undo_WhenConfirmedInAdvanceAndTheRuleNoLongerHasTheDate_ItDisappearsWithItsTransaction()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 16, pagada por adelantado el 16/01; después la regla termina el
            // 31/12, así que ya no genera el 16/01, pero lo guardado se conserva (C10)
            var dueDate = new DateOnly(2027, 1, 16);
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Cable",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [16]),
                cancellationToken);

            var transactionId = await OccurrenceTestData.Confirm(_fixture, rule, dueDate, cancellationToken);
            rule = await OccurrenceTestData.SetEndDate(_fixture, rule.Id, new DateOnly(2026, 12, 31), cancellationToken);

            // Act
            var result = await _handler.Undo(Command(rule, dueDate), cancellationToken);

            // Assert: sin fila, sin Programada en esa fecha y sin pago
            Assert.True(result.IsEmpty);
            Assert.Empty(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            Assert.False(rule.IsScheduled(dueDate, [], Today));

            var transaction = await OccurrenceTestData.FindTransactionIncludingDeleted(_fixture, transactionId, cancellationToken);
            Assert.NotNull(transaction);
            Assert.True(transaction.IsDeleted);
        }

        [Fact]
        public async Task Undo_WhenAlreadyDueAndTheRuleNoLongerHasTheDate_ItStaysPending()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 10, omitida hoy; después la regla termina ayer, pero el vencimiento
            // ya llegó: la fila se conserva
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Revista",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [10]),
                cancellationToken);

            await OccurrenceTestData.Skip(_fixture, rule, Today, cancellationToken);
            await OccurrenceTestData.SetEndDate(_fixture, rule.Id, new DateOnly(2026, 12, 9), cancellationToken);

            // Act
            var result = await _handler.Undo(Command(rule, Today), cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            Assert.Equal((Today, OccurrenceStatus.Pending), (occurrence.DueDate, occurrence.Status));
        }

        [Theory]
        [InlineData("regla inexistente", nameof(OccurrenceUndoCommand.RecurringTransactionId))]
        [InlineData("Pendiente", nameof(OccurrenceUndoCommand.DueDate))]
        [InlineData("Programada", nameof(OccurrenceUndoCommand.DueDate))]
        public async Task Undo_WhenThereIsNothingToUndo_ReturnsTheErrorOnTheFieldAndChangesNothing(
            string scenario,
            string expectedProperty)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 10; el 10/12 está Pendiente y el 10/01 es Programada
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                $"Nada que deshacer {scenario}",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [10]),
                cancellationToken);

            var command = scenario switch
            {
                "regla inexistente" => new OccurrenceUndoCommand { RecurringTransactionId = 999999, DueDate = Today },
                "Pendiente" => Command(rule, Today),
                "Programada" => Command(rule, new DateOnly(2027, 1, 10)),
                _ => throw new ArgumentOutOfRangeException(nameof(scenario)),
            };

            // Act
            var result = await _handler.Undo(command, cancellationToken);

            // Assert
            var error = Assert.Single(result);
            Assert.Equal(expectedProperty, error.PropertyName);

            var occurrence = Assert.Single(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            Assert.Equal((Today, OccurrenceStatus.Pending), (occurrence.DueDate, occurrence.Status));
        }

        [Fact]
        public async Task Undo_WhenAutomaticallyConfirmedToday_LeavesItPendingWithoutTheMarkAndDeletesThePayment()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 10 con confirmación automática: hoy se confirmó sola
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Automática de hoy",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [10]),
                cancellationToken,
                autoConfirm: true);

            var transactionId = Assert.Single(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken))
                .TransactionId!.Value;

            // Act
            var result = await _handler.Undo(Command(rule, Today), cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            Assert.Equal(OccurrenceStatus.Pending, occurrence.Status);
            Assert.Null(occurrence.ConfirmedBy);
            Assert.False(occurrence.AutoConfirmFailed);

            var transaction = await OccurrenceTestData.FindTransactionIncludingDeleted(_fixture, transactionId, cancellationToken);
            Assert.True(transaction!.IsDeleted);
        }

        [Fact]
        public async Task Undo_AfterConfirmingOneWithTheAutoConfirmFailedMark_LeavesItOverdueWithoutTheMark()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 8 con confirmación automática, procesada tarde (Vencida con la
            // marca) y confirmada a mano
            var dueDate = new DateOnly(2026, 12, 8);
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Marcada a deshacer",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [8]),
                cancellationToken,
                autoConfirm: true);

            await OccurrenceTestData.Confirm(_fixture, rule, dueDate, cancellationToken);

            // Act
            var result = await _handler.Undo(Command(rule, dueDate), cancellationToken);

            // Assert: deshacer no vuelve a poner la marca (C13)
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            Assert.Equal(OccurrenceStatus.Pending, occurrence.Status);
            Assert.False(occurrence.AutoConfirmFailed);
        }

        private static OccurrenceUndoCommand Command(RecurringTransaction rule, DateOnly dueDate)
        {
            return new OccurrenceUndoCommand
            {
                RecurringTransactionId = rule.Id,
                DueDate = dueDate,
            };
        }
    }
}
