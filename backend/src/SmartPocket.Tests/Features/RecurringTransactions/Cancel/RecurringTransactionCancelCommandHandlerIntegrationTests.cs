using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.RecurringTransactions.Cancel;
using SmartPocket.Features.RecurringTransactions.Get;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.RecurringTransactions.Upcoming;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.RecurringTransactions.Cancel
{
    [IntegrationTest]
    public class RecurringTransactionCancelCommandHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        // Hoy: jueves 2026-12-10 en Buenos Aires
        private static readonly DateOnly Today = RecurringTestData.Today;

        // 20/08/2026 al mediodía en Buenos Aires
        private static readonly DateTimeOffset AugustTwentieth = new(2026, 8, 20, 15, 0, 0, TimeSpan.Zero);

        private readonly IntegrationTestFixture _fixture;
        private readonly RecurringTransactionCancelCommandHandler _handler;

        public RecurringTransactionCancelCommandHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;

            var context = fixture.SmartPocketContext;
            _handler = new RecurringTransactionCancelCommandHandler(
                context,
                new RecurringTransactionCancelCommandValidator(context),
                new DueOccurrenceProcessor(context),
                TestUserClock.At(RecurringTestData.Now));
        }

        [Fact]
        public async Task Cancel_WithOverdueAndPaidInAdvance_KeepsThemAndHasNoScheduledAfterToday()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 5 desde el 01/11; el 05/11 y el 05/12 son Vencidas y el 05/01 se
            // pagó por adelantado
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Expensas cancelar",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]),
                cancellationToken);

            var transactionId = await OccurrenceTestData.Confirm(_fixture, rule, new DateOnly(2027, 1, 5), cancellationToken);

            // Act
            var result = await _handler.Cancel(Command(rule), cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);

            var saved = await GetRule(rule.Id, cancellationToken);
            Assert.Equal(Today, saved.CancelledOn);

            // Lo guardado se conserva, también el pago por adelantado (H9, C10)
            var occurrences = await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken);
            Assert.Equal(
                [
                    (new DateOnly(2026, 11, 5), OccurrenceStatus.Pending),
                    (new DateOnly(2026, 12, 5), OccurrenceStatus.Pending),
                    (new DateOnly(2027, 1, 5), OccurrenceStatus.Confirmed),
                ],
                occurrences.Select(x => (x.DueDate, x.Status)));
            Assert.Equal(transactionId, occurrences[^1].TransactionId);

            var transaction = await OccurrenceTestData.FindTransactionIncludingDeleted(_fixture, transactionId, cancellationToken);
            Assert.False(transaction!.IsDeleted);

            // En Próximos siguen las Vencidas y el pago, pero no hay Programadas después de hoy
            var upcoming = await GetUpcoming(rule.Id, new DateOnly(2027, 3, 31), cancellationToken);
            Assert.Equal(
                [
                    (new DateOnly(2026, 11, 5), OccurrenceStatus.Pending),
                    (new DateOnly(2026, 12, 5), OccurrenceStatus.Pending),
                    (new DateOnly(2027, 1, 5), OccurrenceStatus.Confirmed),
                ],
                upcoming.Select(x => (x.DueDate, x.Status)));

            // El pago por adelantado ya no está en la regla: al deshacerlo, desaparece (C10)
            Assert.True(upcoming[^1].DisappearsOnUndo);
        }

        [Fact]
        public async Task Cancel_OnADueDateWithAutoConfirm_StoresTodayBeforeCancelling()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 10 desde hoy, con confirmación automática, sin procesar todavía
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Seguro cancelar hoy",
                new RecurrencePattern(RecurrenceFrequency.Monthly, Today, DaysOfMonth: [10]),
                cancellationToken,
                storeDueOccurrences: false,
                autoConfirm: true);

            // Act
            var result = await _handler.Cancel(Command(rule), cancellationToken);

            // Assert: el vencimiento de hoy se guarda (y se confirma solo); el 10/01 ya no viene
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            Assert.Equal(Today, occurrence.DueDate);
            Assert.Equal(OccurrenceStatus.Confirmed, occurrence.Status);
            Assert.Equal(OccurrenceConfirmedBy.Automatic, occurrence.ConfirmedBy);

            var upcoming = await GetUpcoming(rule.Id, new DateOnly(2027, 2, 28), cancellationToken);
            Assert.Equal([Today], upcoming.Select(x => x.DueDate));
        }

        [Fact]
        public async Task Confirm_AnOverdueOfACancelledRule_ConfirmsIt()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 5 desde el 01/11, cancelada hoy con el 05/11 y el 05/12 vencidos
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Internet vencida cancelada",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]),
                cancellationToken);

            await OccurrenceTestData.Cancel(_fixture, rule, cancellationToken);

            // Act
            var transactionId = await OccurrenceTestData.Confirm(_fixture, rule, new DateOnly(2026, 11, 5), cancellationToken);

            // Assert: lo vencido se sigue pudiendo resolver (H9)
            var occurrences = await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken);
            Assert.Equal(OccurrenceStatus.Confirmed, occurrences[0].Status);
            Assert.Equal(transactionId, occurrences[0].TransactionId);
        }

        [Fact]
        public async Task Cancel_AFinishedRule_ReturnsAnErrorAndDoesNotCancelIt()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: pago único del 05/11, ya omitido: no le queda nada por resolver
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Patente cancelar",
                new RecurrencePattern(RecurrenceFrequency.Once, new DateOnly(2026, 11, 5)),
                cancellationToken);

            await OccurrenceTestData.Skip(_fixture, rule, new DateOnly(2026, 11, 5), cancellationToken);

            // Act
            var result = await _handler.Cancel(Command(rule), cancellationToken);

            // Assert
            var error = Assert.Single(result);
            Assert.Equal("Solo se puede cancelar una regla activa.", error.Message);

            var saved = await GetRule(rule.Id, cancellationToken);
            Assert.Null(saved.CancelledOn);
        }

        [Fact]
        public async Task Cancel_ACancelledRule_ReturnsAnErrorAndKeepsTheCancellationDate()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 5 desde el 01/07, cancelada el 20/08
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Gimnasio cancelada dos veces",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 7, 1), DaysOfMonth: [5]),
                cancellationToken,
                storeDueOccurrences: false);

            await OccurrenceTestData.Cancel(_fixture, rule, cancellationToken, now: AugustTwentieth);

            // Act
            var result = await _handler.Cancel(Command(rule), cancellationToken);

            // Assert
            var error = Assert.Single(result);
            Assert.Equal("Solo se puede cancelar una regla activa.", error.Message);

            var saved = await GetRule(rule.Id, cancellationToken);
            Assert.Equal(new DateOnly(2026, 8, 20), saved.CancelledOn);
        }

        [Fact]
        public async Task ProcessAll_AfterTheCancellation_DoesNotStoreLaterDueDates()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 5 desde el 01/07, cancelada el 20/08 (con el 05/07 y el 05/08 guardados)
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Club cancelado",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 7, 1), DaysOfMonth: [5]),
                cancellationToken,
                storeDueOccurrences: false);

            await OccurrenceTestData.Cancel(_fixture, rule, cancellationToken, now: AugustTwentieth);

            var processor = new DueOccurrenceProcessor(_fixture.SmartPocketContext);

            // Act: el job corre hoy, 10/12
            await processor.ProcessAll(Today, cancellationToken);

            // Assert: del 05/09 al 05/12 no se guarda nada
            var occurrences = await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken);
            Assert.Equal(
                [new DateOnly(2026, 7, 5), new DateOnly(2026, 8, 5)],
                occurrences.Select(x => x.DueDate));
        }

        [Fact]
        public async Task GetAll_ACancelledRuleWithOverdue_IsCancelledWithTheOldestOverdue()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 5 desde el 01/11, cancelada hoy con el 05/11 y el 05/12 vencidos
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Streaming cancelado",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]),
                cancellationToken);

            await OccurrenceTestData.Cancel(_fixture, rule, cancellationToken);

            var handler = new RecurringTransactionGetQueryHandler(
                _fixture.SmartPocketContext,
                TestUserClock.At(RecurringTestData.Now));

            // Act
            var rules = await handler.GetAll(cancellationToken);

            // Assert
            var dto = Assert.Single(rules, x => x.Id == rule.Id);
            Assert.Equal(RecurringTransactionStatus.Cancelled, dto.Status);
            Assert.Equal(Today, dto.CancelledOn);
            Assert.Equal(new DateOnly(2026, 11, 5), dto.NextOccurrenceDate);
            Assert.Equal(2, dto.OverdueCount);
        }

        private static RecurringTransactionCancelCommand Command(RecurringTransaction rule)
        {
            return new RecurringTransactionCancelCommand { RecurringTransactionId = rule.Id };
        }

        private async Task<RecurringTransaction> GetRule(int ruleId, CancellationToken cancellationToken)
        {
            _fixture.SmartPocketContext.DiscardAllChanges();

            return await _fixture.SmartPocketContext.Query<RecurringTransaction>()
                .AsNoTracking()
                .SingleAsync(x => x.Id == ruleId, cancellationToken);
        }

        /// <summary>
        /// Las ocurrencias de la regla en Próximos hasta <paramref name="to"/>: sus Vencidas y lo que viene.
        /// </summary>
        private async Task<List<OccurrenceItemDTO>> GetUpcoming(
            int ruleId,
            DateOnly to,
            CancellationToken cancellationToken)
        {
            _fixture.SmartPocketContext.DiscardAllChanges();

            var userClock = TestUserClock.At(RecurringTestData.Now);
            var handler = new RecurringTransactionUpcomingQueryHandler(
                _fixture.SmartPocketContext,
                new RecurringTransactionUpcomingRequestValidator(userClock),
                userClock);

            var result = await handler.GetUpcoming(new RecurringTransactionUpcomingRequest { To = to }, cancellationToken);

            return result.Value.Where(x => x.RecurringTransactionId == ruleId).ToList();
        }
    }
}
