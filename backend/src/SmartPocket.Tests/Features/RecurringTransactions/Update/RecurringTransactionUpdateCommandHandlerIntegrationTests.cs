using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.ConfirmOccurrence;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.RecurringTransactions.Upcoming;
using SmartPocket.Features.RecurringTransactions.Update;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.RecurringTransactions.Update
{
    [IntegrationTest]
    public class RecurringTransactionUpdateCommandHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        // Hoy: jueves 2026-12-10 en Buenos Aires
        private static readonly DateOnly Today = RecurringTestData.Today;

        // 20/08/2026 al mediodía en Buenos Aires
        private static readonly DateTimeOffset AugustTwentieth = new(2026, 8, 20, 15, 0, 0, TimeSpan.Zero);

        private readonly IntegrationTestFixture _fixture;
        private readonly RecurringTransactionUpdateCommandHandler _handler;

        public RecurringTransactionUpdateCommandHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;

            var context = fixture.SmartPocketContext;
            var userClock = TestUserClock.At(RecurringTestData.Now);
            _handler = new RecurringTransactionUpdateCommandHandler(
                context,
                new RecurringTransactionUpdateCommandValidator(context),
                new DueOccurrenceProcessor(context),
                userClock);
        }

        [Fact]
        public async Task Update_ChangingOnlyTheData_KeepsTheStoredOccurrencesAsTheyWere()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 5 desde el 01/11, con confirmación automática; el 05/11 está
            // Confirmado y el 05/12 quedó Pendiente con la marca
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Alquiler",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]),
                cancellationToken,
                autoConfirm: true);

            var transactionId = await OccurrenceTestData.Confirm(_fixture, rule, new DateOnly(2026, 11, 5), cancellationToken);

            var command = CommandFrom(rule);
            command.Description = "Alquiler nuevo";
            command.PlannedAmount = 30000;
            command.AutoConfirm = false;

            // Act
            var result = await _handler.Update(command, cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);

            var saved = await GetRule(rule.Id, cancellationToken);
            Assert.Equal("Alquiler nuevo", saved.Description);
            Assert.Equal(30000, saved.PlannedAmount);
            Assert.False(saved.AutoConfirm);
            Assert.Equal(Today, saved.GeneratesFrom);

            // Lo guardado no cambia, ni siquiera la Pendiente (P1, H24)
            var occurrences = await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken);
            Assert.Collection(
                occurrences,
                x =>
                {
                    Assert.Equal(OccurrenceStatus.Confirmed, x.Status);
                    Assert.Equal(transactionId, x.TransactionId);
                    Assert.Equal("Alquiler", x.Description);
                },
                x =>
                {
                    Assert.Equal(new DateOnly(2026, 12, 5), x.DueDate);
                    Assert.Equal(OccurrenceStatus.Pending, x.Status);
                    Assert.True(x.AutoConfirmFailed);
                    Assert.Equal("Alquiler", x.Description);
                    Assert.Equal(25000, x.PlannedAmount);
                });

            // Las Programadas salen con los datos nuevos
            var next = (await GetUpcoming(rule.Id, new DateOnly(2027, 1, 31), cancellationToken)).Last();
            Assert.Equal(new DateOnly(2027, 1, 5), next.DueDate);
            Assert.Equal("Alquiler nuevo", next.Description);
            Assert.Equal(30000, next.Amount);
        }

        [Fact]
        public async Task Update_ChangingThePatternWithAnOverdueOfTheOldPattern_KeepsTheOverdue()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 5 desde el 01/11; el 05/11 y el 05/12 son Vencidas
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Expensas",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]),
                cancellationToken);

            var command = CommandFrom(rule);
            command.DaysOfMonth = [20];

            // Act
            var result = await _handler.Update(command, cancellationToken);

            // Assert: las Vencidas del patrón viejo quedan; el 20/11 (del hueco) no aparece
            Assert.True(result.IsEmpty);

            var upcoming = await GetUpcoming(rule.Id, new DateOnly(2027, 1, 31), cancellationToken);
            Assert.Equal(
                [
                    (new DateOnly(2026, 11, 5), OccurrenceStatus.Pending),
                    (new DateOnly(2026, 12, 5), OccurrenceStatus.Pending),
                    (new DateOnly(2026, 12, 20), OccurrenceStatus.Scheduled),
                    (new DateOnly(2027, 1, 20), OccurrenceStatus.Scheduled),
                ],
                upcoming.Select(x => (x.DueDate, x.Status)));
        }

        [Fact]
        public async Task Update_ChangingThePatternKeepingTheStartDate_StoredOutOfTheNewCalendarCount()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: día 10, 12 veces desde el 09/09; guardadas del 10/09 al 10/12
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Cuotas día 10",
                new RecurrencePattern(
                    RecurrenceFrequency.Monthly,
                    new DateOnly(2026, 9, 9),
                    DaysOfMonth: [10],
                    OccurrenceCount: 12),
                cancellationToken);

            var command = CommandFrom(rule);
            command.DaysOfMonth = [15];

            // Act
            var result = await _handler.Update(command, cancellationToken);

            // Assert: 4 guardadas + 8 Programadas (12 − 4), las próximas desde hoy: del 15/12 al 15/07/2027
            Assert.True(result.IsEmpty);

            var upcoming = await GetUpcoming(rule.Id, new DateOnly(2028, 12, 31), cancellationToken);
            Assert.Equal(12, upcoming.Count);
            Assert.Equal(
                [new DateOnly(2026, 9, 10), new DateOnly(2026, 10, 10), new DateOnly(2026, 11, 10), Today],
                upcoming.Take(4).Select(x => x.DueDate));
            Assert.Equal(
                [new DateOnly(2026, 12, 15), .. Enumerable.Range(1, 7).Select(month => new DateOnly(2027, month, 15))],
                upcoming.Skip(4).Select(x => x.DueDate));
        }

        [Fact]
        public async Task Update_MovingTheStartDate_StoredBeforeItDoNotCount()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: día 10, 12 veces desde el 09/09; guardadas del 10/09 al 10/12
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Cuotas desde mañana",
                new RecurrencePattern(
                    RecurrenceFrequency.Monthly,
                    new DateOnly(2026, 9, 9),
                    DaysOfMonth: [10],
                    OccurrenceCount: 12),
                cancellationToken);

            var command = CommandFrom(rule);
            command.DaysOfMonth = [15];
            command.StartDate = Today.AddDays(1);

            // Act
            var result = await _handler.Update(command, cancellationToken);

            // Assert: 12 Programadas desde el 15/12, después de las 4 guardadas
            Assert.True(result.IsEmpty);

            var upcoming = await GetUpcoming(rule.Id, new DateOnly(2028, 12, 31), cancellationToken);
            Assert.Equal(16, upcoming.Count);
            Assert.Equal(new DateOnly(2026, 12, 15), upcoming[4].DueDate);
            Assert.Equal(new DateOnly(2027, 11, 15), upcoming[^1].DueDate);
        }

        [Fact]
        public async Task Update_ExtendingTheInstallments_AddsScheduledAfterTheStored()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: día 10, 3 veces desde el 01/10: las tres ya están guardadas
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Tres cuotas",
                new RecurrencePattern(
                    RecurrenceFrequency.Monthly,
                    new DateOnly(2026, 10, 1),
                    DaysOfMonth: [10],
                    OccurrenceCount: 3),
                cancellationToken);

            var command = CommandFrom(rule);
            command.OccurrenceCount = 6;

            // Act
            var result = await _handler.Update(command, cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);

            var upcoming = await GetUpcoming(rule.Id, new DateOnly(2028, 12, 31), cancellationToken);
            Assert.Equal(
                [
                    new DateOnly(2026, 10, 10),
                    new DateOnly(2026, 11, 10),
                    Today,
                    new DateOnly(2027, 1, 10),
                    new DateOnly(2027, 2, 10),
                    new DateOnly(2027, 3, 10),
                ],
                upcoming.Select(x => x.DueDate));
        }

        [Fact]
        public async Task Update_WhenTheNewPatternFallsOnAStoredDate_ItStaysAndCounts()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 10, sin fin, desde el 01/12; el 10/01 se pagó por adelantado
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Gimnasio",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [10]),
                cancellationToken);

            var transactionId = await OccurrenceTestData.Confirm(_fixture, rule, new DateOnly(2027, 1, 10), cancellationToken);

            // Se pasa a "Después de 3 veces" y a los días 10 y 25
            var command = CommandFrom(rule);
            command.DaysOfMonth = [10, 25];
            command.OccurrenceCount = 3;

            // Act
            var result = await _handler.Update(command, cancellationToken);

            // Assert: 10/12, 25/12 y el 10/01 ya pagado, que queda como está y es la tercera vez (C9)
            Assert.True(result.IsEmpty);

            var upcoming = await GetUpcoming(rule.Id, new DateOnly(2028, 12, 31), cancellationToken);
            Assert.Equal(
                [
                    (Today, OccurrenceStatus.Pending),
                    (new DateOnly(2026, 12, 25), OccurrenceStatus.Scheduled),
                    (new DateOnly(2027, 1, 10), OccurrenceStatus.Confirmed),
                ],
                upcoming.Select(x => (x.DueDate, x.Status)));

            var occurrence = (await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken)).Last();
            Assert.Equal(transactionId, occurrence.TransactionId);
        }

        [Fact]
        public async Task Update_WithStoredOutOfTheNewCalendar_ConfirmingInAdvanceBeyondTheEndIsRejected()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: día 10, 12 veces desde el 09/09, cambiada al día 15 sin tocar "Comienza el":
            // con 4 guardadas quedan 8 Programadas, del 15/12 al 15/07/2027, así que el 15/08/2027 (la
            // fecha 12 del patrón) ya no es Programada
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Cuotas por adelantado",
                new RecurrencePattern(
                    RecurrenceFrequency.Monthly,
                    new DateOnly(2026, 9, 9),
                    DaysOfMonth: [10],
                    OccurrenceCount: 12),
                cancellationToken);

            var command = CommandFrom(rule);
            command.DaysOfMonth = [15];
            Assert.True((await _handler.Update(command, cancellationToken)).IsEmpty);

            var userClock = TestUserClock.At(RecurringTestData.Now);
            var confirmHandler = new OccurrenceConfirmCommandHandler(
                _fixture.SmartPocketContext,
                new OccurrenceConfirmCommandValidator(_fixture.SmartPocketContext, userClock),
                userClock);

            // Act
            var result = await confirmHandler.Confirm(new OccurrenceConfirmCommand
            {
                RecurringTransactionId = rule.Id,
                DueDate = new DateOnly(2027, 8, 15),
                Amount = 25000,
                PaymentDate = Today,
                AccountId = rule.AccountId,
                CategoryId = rule.CategoryId,
                Description = rule.Description,
            }, cancellationToken);

            // Assert
            var error = Assert.Single(result);
            Assert.Equal(nameof(OccurrenceConfirmCommand.DueDate), error.PropertyName);
            Assert.Equal(4, (await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken)).Count);
        }

        [Fact]
        public async Task Update_WhenTodayWasDueAndNotStored_StoresItWithTheOldData()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 10; el job todavía no guardó el vencimiento de hoy
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Luz",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [10]),
                cancellationToken,
                storeDueOccurrences: false);

            var command = CommandFrom(rule);
            command.PlannedAmount = 30000;
            command.DaysOfMonth = [10, 20];

            // Act
            var result = await _handler.Update(command, cancellationToken);

            // Assert: se guarda una sola vez, con el monto viejo
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            Assert.Equal(Today, occurrence.DueDate);
            Assert.Equal(OccurrenceStatus.Pending, occurrence.Status);
            Assert.Equal(25000, occurrence.PlannedAmount);
        }

        [Fact]
        public async Task Update_WhenTodayIsDueWithTheNewData_StoresItLikeCreating()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 20; se cambia al día 10 (hoy) con confirmación automática
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Seguro",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [20]),
                cancellationToken);

            var command = CommandFrom(rule);
            command.DaysOfMonth = [10];
            command.PlannedAmount = 30000;
            command.AutoConfirm = true;

            // Act
            var result = await _handler.Update(command, cancellationToken);

            // Assert (C12)
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await OccurrenceTestData.GetOccurrences(_fixture, rule.Id, cancellationToken));
            Assert.Equal(Today, occurrence.DueDate);
            Assert.Equal(OccurrenceStatus.Confirmed, occurrence.Status);
            Assert.Equal(OccurrenceConfirmedBy.Automatic, occurrence.ConfirmedBy);

            var transaction = await _fixture.SmartPocketContext.Query<Transaction>()
                .AsNoTracking()
                .SingleAsync(x => x.Id == occurrence.TransactionId, cancellationToken);
            Assert.Equal(30000, transaction.Amount);
            Assert.Equal(Today, transaction.EffectiveDate);
        }

        [Fact]
        public async Task Update_WithAnEndThatLeavesEverythingInThePast_FinishesTheRule()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 5 desde el 01/11, con el 05/11 y el 05/12 ya confirmados
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Termina hoy",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]),
                cancellationToken);

            await OccurrenceTestData.Confirm(_fixture, rule, new DateOnly(2026, 11, 5), cancellationToken);
            await OccurrenceTestData.Confirm(_fixture, rule, new DateOnly(2026, 12, 5), cancellationToken);

            var command = CommandFrom(rule);
            command.EndDate = Today;

            // Act
            var result = await _handler.Update(command, cancellationToken);

            // Assert: no es un error (H28); no queda nada por resolver
            Assert.True(result.IsEmpty);
            Assert.Empty(await GetUpcoming(rule.Id, new DateOnly(2028, 12, 31), cancellationToken));
        }

        [Fact]
        public async Task Update_KeepingAPastEndDate_SavesTheChange()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 5 desde el 01/10 hasta el 30/11: ya está Finalizada si se resolvió todo
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Gimnasio terminado",
                new RecurrencePattern(
                    RecurrenceFrequency.Monthly,
                    new DateOnly(2026, 10, 1),
                    DaysOfMonth: [5],
                    EndDate: new DateOnly(2026, 11, 30)),
                cancellationToken);

            var command = CommandFrom(rule);
            command.Description = "Gimnasio viejo";

            // Act
            var result = await _handler.Update(command, cancellationToken);

            // Assert: "Termina el" queda como estaba aunque sea pasado (C8, corregida en el ticket 11)
            Assert.True(result.IsEmpty);

            var saved = await GetRule(rule.Id, cancellationToken);
            Assert.Equal("Gimnasio viejo", saved.Description);
            Assert.Equal(new DateOnly(2026, 11, 30), saved.EndDate);
        }

        [Theory]
        [InlineData("regla inexistente", nameof(RecurringTransactionUpdateCommand.Id))]
        [InlineData("\"Comienza el\" pasado distinto del actual", nameof(RecurringTransactionUpdateCommand.StartDate))]
        [InlineData("\"Termina el\" pasado distinto del actual", nameof(RecurringTransactionUpdateCommand.EndDate))]
        [InlineData("patrón sin fechas", nameof(RecurringTransactionUpdateCommand.EndDate))]
        [InlineData("monto cero", nameof(RecurringTransactionUpdateCommand.PlannedAmount))]
        [InlineData("cuenta inexistente", nameof(RecurringTransactionUpdateCommand.AccountId))]
        public async Task Update_WithInvalidData_ReturnsTheErrorOnTheFieldAndChangesNothing(
            string scenario,
            string expectedProperty)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 5 desde el 01/11
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                $"Inválida {scenario}",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [5]),
                cancellationToken);

            var command = CommandFrom(rule);

            switch (scenario)
            {
                case "regla inexistente": command.Id = 999999; break;
                case "\"Comienza el\" pasado distinto del actual": command.StartDate = new DateOnly(2026, 11, 2); break;
                case "\"Termina el\" pasado distinto del actual": command.EndDate = Today.AddDays(-1); break;
                case "patrón sin fechas":
                    command.StartDate = Today.AddDays(1);
                    command.EndDate = Today.AddDays(2);
                    break;
                case "monto cero": command.PlannedAmount = 0; break;
                case "cuenta inexistente": command.AccountId = 999999; break;
                default: throw new ArgumentOutOfRangeException(nameof(scenario));
            }

            // Act
            var result = await _handler.Update(command, cancellationToken);

            // Assert
            var error = Assert.Single(result);
            Assert.Equal(expectedProperty, error.PropertyName);

            var saved = await GetRule(rule.Id, cancellationToken);
            Assert.Equal(new DateOnly(2026, 11, 1), saved.StartDate);
            Assert.Equal(new DateOnly(2026, 11, 1), saved.GeneratesFrom);
        }

        /// <summary>
        /// Un comando que deja la regla como está.
        /// </summary>
        [Fact]
        public async Task Update_ACancelledRuleKeepingTheStartDate_ReactivatesItAndTheGapCountsForTheEnd()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: día 5, 12 veces desde el 01/07 (hasta el 05/06/2027), cancelada el 20/08 con el
            // 05/07 y el 05/08 guardados
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Gimnasio reactivado",
                new RecurrencePattern(
                    RecurrenceFrequency.Monthly,
                    new DateOnly(2026, 7, 1),
                    DaysOfMonth: [5],
                    OccurrenceCount: 12),
                cancellationToken,
                storeDueOccurrences: false);

            await OccurrenceTestData.Cancel(_fixture, rule, cancellationToken, now: AugustTwentieth);

            // Act: se edita sin cambiar nada
            var result = await _handler.Update(CommandFrom(rule), cancellationToken);

            // Assert: vuelve a estar Activa desde hoy (H10)
            Assert.True(result.IsEmpty);

            var saved = await GetRule(rule.Id, cancellationToken);
            Assert.Null(saved.CancelledOn);
            Assert.Equal(Today, saved.GeneratesFrom);

            // Del 05/09 al 05/12 no se genera nada (el hueco), pero cuenta para las 12 veces: quedan
            // del 05/01 al 05/06/2027
            var upcoming = await GetUpcoming(rule.Id, new DateOnly(2027, 12, 31), cancellationToken);
            Assert.Equal(
                [
                    (new DateOnly(2026, 7, 5), OccurrenceStatus.Pending),
                    (new DateOnly(2026, 8, 5), OccurrenceStatus.Pending),
                    (new DateOnly(2027, 1, 5), OccurrenceStatus.Scheduled),
                    (new DateOnly(2027, 2, 5), OccurrenceStatus.Scheduled),
                    (new DateOnly(2027, 3, 5), OccurrenceStatus.Scheduled),
                    (new DateOnly(2027, 4, 5), OccurrenceStatus.Scheduled),
                    (new DateOnly(2027, 5, 5), OccurrenceStatus.Scheduled),
                    (new DateOnly(2027, 6, 5), OccurrenceStatus.Scheduled),
                ],
                upcoming.Select(x => (x.DueDate, x.Status)));
        }

        [Fact]
        public async Task Update_ACancelledRuleMovingTheStartDate_ReactivatesItFromTheNewStart()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: día 5, 12 veces desde el 01/07, cancelada el 20/08 con el 05/07 y el 05/08 guardados
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Club reactivado",
                new RecurrencePattern(
                    RecurrenceFrequency.Monthly,
                    new DateOnly(2026, 7, 1),
                    DaysOfMonth: [5],
                    OccurrenceCount: 12),
                cancellationToken,
                storeDueOccurrences: false);

            await OccurrenceTestData.Cancel(_fixture, rule, cancellationToken, now: AugustTwentieth);

            var command = CommandFrom(rule);
            command.StartDate = Today;

            // Act
            var result = await _handler.Update(command, cancellationToken);

            // Assert: las 12 veces se cuentan desde el nuevo inicio, del 05/01 al 05/12/2027; las
            // Vencidas de antes siguen
            Assert.True(result.IsEmpty);

            var saved = await GetRule(rule.Id, cancellationToken);
            Assert.Null(saved.CancelledOn);

            var upcoming = await GetUpcoming(rule.Id, new DateOnly(2028, 12, 31), cancellationToken);
            Assert.Equal(
                [
                    (new DateOnly(2026, 7, 5), OccurrenceStatus.Pending),
                    (new DateOnly(2026, 8, 5), OccurrenceStatus.Pending),
                    .. Enumerable.Range(1, 12).Select(month => (new DateOnly(2027, month, 5), OccurrenceStatus.Scheduled)),
                ],
                upcoming.Select(x => (x.DueDate, x.Status)));
        }

        private static RecurringTransactionUpdateCommand CommandFrom(RecurringTransaction rule)
        {
            var pattern = rule.GetPattern();

            return new RecurringTransactionUpdateCommand
            {
                Id = rule.Id,
                AccountId = rule.AccountId,
                CategoryId = rule.CategoryId,
                Description = rule.Description,
                PlannedAmount = rule.PlannedAmount,
                Frequency = pattern.Frequency,
                Interval = pattern.Interval,
                DaysOfWeek = [.. pattern.DaysOfWeek ?? []],
                DaysOfMonth = [.. pattern.DaysOfMonth ?? []],
                StartDate = pattern.StartDate,
                EndDate = pattern.EndDate,
                OccurrenceCount = pattern.OccurrenceCount,
                AutoConfirm = rule.AutoConfirm,
            };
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
