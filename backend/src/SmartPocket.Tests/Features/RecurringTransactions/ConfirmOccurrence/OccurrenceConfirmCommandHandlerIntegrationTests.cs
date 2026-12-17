using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.ConfirmOccurrence;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.RecurringTransactions.SkipOccurrence;
using SmartPocket.Tests.Infrastructures;
using SmartPocket.Tests.TestData;

namespace SmartPocket.Tests.Features.RecurringTransactions.ConfirmOccurrence
{
    [IntegrationTest]
    public class OccurrenceConfirmCommandHandlerIntegrationTests : IClassFixture<IntegrationTestFixture>
    {
        // Hoy: jueves 2026-12-10 en Buenos Aires
        private static readonly DateTimeOffset Now = new(2026, 12, 10, 15, 0, 0, TimeSpan.Zero);
        private static readonly DateOnly Today = new(2026, 12, 10);

        private readonly IntegrationTestFixture _fixture;
        private readonly OccurrenceConfirmCommandHandler _handler;

        public OccurrenceConfirmCommandHandlerIntegrationTests(IntegrationTestFixture fixture)
        {
            _fixture = fixture;

            var userClock = TestUserClock.At(Now);
            _handler = new OccurrenceConfirmCommandHandler(
                fixture.SmartPocketContext,
                new OccurrenceConfirmCommandValidator(fixture.SmartPocketContext, userClock),
                userClock);
        }

        [Fact]
        public async Task Confirm_WhenPendingOfToday_CreatesTheTransactionAndLeavesItConfirmedManually()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 10, ya guardada como Pendiente
            var (rule, account, category) = await AddRuleWithStoredOccurrences(
                "Alquiler",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [10]),
                cancellationToken);

            var command = new OccurrenceConfirmCommand
            {
                RecurringTransactionId = rule.Id,
                DueDate = Today,
                Amount = 410000,
                PaymentDate = new DateOnly(2026, 12, 9),
                AccountId = account.Id,
                CategoryId = category.Id,
                Description = "Alquiler diciembre",
            };

            // Act
            var result = await _handler.Confirm(command, cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await GetOccurrences(rule.Id, cancellationToken));
            Assert.Equal(Today, occurrence.DueDate);
            Assert.Equal(OccurrenceStatus.Confirmed, occurrence.Status);
            Assert.Equal(OccurrenceConfirmedBy.Manual, occurrence.ConfirmedBy);

            var transaction = await GetTransaction(occurrence.TransactionId, cancellationToken);
            Assert.Equal(TransactionSourceType.RecurringTransaction, transaction.TransactionSourceId);
            Assert.Equal(account.Id, transaction.AccountId);
            Assert.Equal(category.Id, transaction.CategoryId);
            Assert.Equal(410000, transaction.Amount);
            Assert.Equal(new DateOnly(2026, 12, 9), transaction.EffectiveDate);
            Assert.Equal("Alquiler diciembre", transaction.Description);
            Assert.False(transaction.IsIncome);

            // La copia de la plantilla no cambia al confirmar (H24, H25)
            Assert.Equal("Alquiler", occurrence.Description);
            Assert.Equal(25000, occurrence.PlannedAmount);
        }

        [Fact]
        public async Task Confirm_WhenOverdue_LeavesItConfirmedAndTheOthersPending()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: diaria desde el 08/12; el 08, 09 y 10 están guardadas como Pendientes
            var (rule, account, category) = await AddRuleWithStoredOccurrences(
                "Diario",
                new RecurrencePattern(RecurrenceFrequency.Daily, new DateOnly(2026, 12, 8)),
                cancellationToken);

            var command = ValidCommand(rule, account, category, new DateOnly(2026, 12, 8));

            // Act
            var result = await _handler.Confirm(command, cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);
            Assert.Equal(
                [
                    (new DateOnly(2026, 12, 8), OccurrenceStatus.Confirmed),
                    (new DateOnly(2026, 12, 9), OccurrenceStatus.Pending),
                    (Today, OccurrenceStatus.Pending),
                ],
                (await GetOccurrences(rule.Id, cancellationToken)).Select(x => (x.DueDate, x.Status)));
        }

        [Fact]
        public async Task Confirm_WhenScheduledInAdvance_StoresItConfirmedWithTheTemplateCopy()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 16; todavía no venció, así que no hay nada guardado
            var (rule, account, category) = await AddRuleWithStoredOccurrences(
                "Internet",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [16]),
                cancellationToken);

            var command = ValidCommand(rule, account, category, new DateOnly(2027, 1, 16));
            command.Amount = 27000;
            command.PaymentDate = Today;

            // Act
            var result = await _handler.Confirm(command, cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await GetOccurrences(rule.Id, cancellationToken));
            Assert.Equal(new DateOnly(2027, 1, 16), occurrence.DueDate);
            Assert.Equal(OccurrenceStatus.Confirmed, occurrence.Status);
            Assert.Equal(OccurrenceConfirmedBy.Manual, occurrence.ConfirmedBy);
            Assert.Equal("Internet", occurrence.Description);
            Assert.Equal(25000, occurrence.PlannedAmount);
            Assert.Equal(account.Id, occurrence.AccountId);
            Assert.Equal(category.Id, occurrence.CategoryId);

            var transaction = await GetTransaction(occurrence.TransactionId, cancellationToken);
            Assert.Equal(27000, transaction.Amount);
            Assert.Equal(Today, transaction.EffectiveDate);
        }

        [Fact]
        public async Task Confirm_WhenTodayIsStillScheduled_StoresItConfirmed()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: vence hoy, pero el job de las 00:10 todavía no la guardó (US 84)
            var (rule, account, category) = await AddRuleWithStoredOccurrences(
                "Patente",
                new RecurrencePattern(RecurrenceFrequency.Once, Today),
                cancellationToken,
                storeDueOccurrences: false);

            // Act
            var result = await _handler.Confirm(ValidCommand(rule, account, category, Today), cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await GetOccurrences(rule.Id, cancellationToken));
            Assert.Equal((Today, OccurrenceStatus.Confirmed), (occurrence.DueDate, occurrence.Status));
            Assert.NotNull(occurrence.TransactionId);
        }

        [Fact]
        public async Task Confirm_WhenTheRuleIsAnIncome_CreatesAnIncome()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: sueldo, vence hoy
            var (rule, account, category) = await AddRuleWithStoredOccurrences(
                "Sueldo",
                new RecurrencePattern(RecurrenceFrequency.Once, Today),
                cancellationToken,
                isIncome: true);

            // Act
            var result = await _handler.Confirm(ValidCommand(rule, account, category, Today), cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await GetOccurrences(rule.Id, cancellationToken));
            var transaction = await GetTransaction(occurrence.TransactionId, cancellationToken);
            Assert.True(transaction.IsIncome);
        }

        [Theory]
        [InlineData("monto cero", nameof(OccurrenceConfirmCommand.Amount))]
        [InlineData("monto negativo", nameof(OccurrenceConfirmCommand.Amount))]
        [InlineData("fecha de pago mañana", nameof(OccurrenceConfirmCommand.PaymentDate))]
        [InlineData("sin fecha de pago", nameof(OccurrenceConfirmCommand.PaymentDate))]
        [InlineData("cuenta inexistente", nameof(OccurrenceConfirmCommand.AccountId))]
        [InlineData("categoría inexistente", nameof(OccurrenceConfirmCommand.CategoryId))]
        [InlineData("sin descripción", nameof(OccurrenceConfirmCommand.Description))]
        [InlineData("descripción de 301 caracteres", nameof(OccurrenceConfirmCommand.Description))]
        [InlineData("regla inexistente", nameof(OccurrenceConfirmCommand.RecurringTransactionId))]
        [InlineData("fecha que no está en la regla", nameof(OccurrenceConfirmCommand.DueDate))]
        [InlineData("fecha pasada sin guardar (el hueco)", nameof(OccurrenceConfirmCommand.DueDate))]
        public async Task Confirm_WithInvalidData_ReturnsTheErrorOnTheFieldAndSavesNothing(
            string scenario,
            string expectedProperty)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 10, "Comienza el" 01/11 pero genera desde el 01/12:
            // el 10/11 es del hueco y no está guardado; el 10/12 está Pendiente
            var (rule, account, category) = await AddRuleWithStoredOccurrences(
                $"Inválida {scenario}",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 11, 1), DaysOfMonth: [10]),
                cancellationToken,
                generatesFrom: new DateOnly(2026, 12, 1));

            var command = ValidCommand(rule, account, category, Today);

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
                case "fecha que no está en la regla": command.DueDate = new DateOnly(2027, 1, 11); break;
                case "fecha pasada sin guardar (el hueco)": command.DueDate = new DateOnly(2026, 11, 10); break;
                default: throw new ArgumentOutOfRangeException(nameof(scenario));
            }

            // Act
            var result = await _handler.Confirm(command, cancellationToken);

            // Assert
            var error = Assert.Single(result);
            Assert.Equal(expectedProperty, error.PropertyName);

            var occurrence = Assert.Single(await GetOccurrences(rule.Id, cancellationToken));
            Assert.Equal(OccurrenceStatus.Pending, occurrence.Status);
        }

        [Fact]
        public async Task Confirm_WithACategoryOfTheOtherType_ReturnsTheErrorOnTheCategory()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: regla de gasto; se elige una categoría de ingreso (H26)
            var (rule, account, category) = await AddRuleWithStoredOccurrences(
                "Gimnasio",
                new RecurrencePattern(RecurrenceFrequency.Once, Today),
                cancellationToken);

            var income = await AddCategory("Ingreso para gimnasio", isIncome: true, cancellationToken);

            var command = ValidCommand(rule, account, category, Today);
            command.CategoryId = income.Id;

            // Act
            var result = await _handler.Confirm(command, cancellationToken);

            // Assert
            var error = Assert.Single(result);
            Assert.Equal(nameof(OccurrenceConfirmCommand.CategoryId), error.PropertyName);
            Assert.Equal(OccurrenceStatus.Pending, Assert.Single(await GetOccurrences(rule.Id, cancellationToken)).Status);
        }

        [Fact]
        public async Task Confirm_WhenAlreadyConfirmed_ReturnsAnErrorAndKeepsTheFirstTransaction()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange
            var (rule, account, category) = await AddRuleWithStoredOccurrences(
                "Seguro",
                new RecurrencePattern(RecurrenceFrequency.Once, Today),
                cancellationToken);

            await _handler.Confirm(ValidCommand(rule, account, category, Today), cancellationToken);
            var confirmed = (await GetOccurrences(rule.Id, cancellationToken)).Single();

            var command = ValidCommand(rule, account, category, Today);
            command.Amount = 99999;

            // Act
            var result = await _handler.Confirm(command, cancellationToken);

            // Assert
            Assert.Single(result);

            var occurrence = Assert.Single(await GetOccurrences(rule.Id, cancellationToken));
            Assert.Equal(confirmed.TransactionId, occurrence.TransactionId);
            Assert.Equal(25000, (await GetTransaction(occurrence.TransactionId, cancellationToken)).Amount);
        }

        [Fact]
        public async Task Confirm_WhenSkipped_LeavesItConfirmedWithTheTransaction()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 16, omitida por adelantado (C5)
            var (rule, account, category) = await AddRuleWithStoredOccurrences(
                "Gas",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [16]),
                cancellationToken);

            var dueDate = new DateOnly(2026, 12, 16);
            var skipHandler = new OccurrenceSkipCommandHandler(
                _fixture.SmartPocketContext,
                new OccurrenceSkipCommandValidator(_fixture.SmartPocketContext),
                TestUserClock.At(Now));
            Assert.True((await skipHandler.Skip(
                new OccurrenceSkipCommand { RecurringTransactionId = rule.Id, DueDate = dueDate },
                cancellationToken)).IsEmpty);

            var command = ValidCommand(rule, account, category, dueDate);
            command.Amount = 31000;

            // Act
            var result = await _handler.Confirm(command, cancellationToken);

            // Assert
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await GetOccurrences(rule.Id, cancellationToken));
            Assert.Equal(OccurrenceStatus.Confirmed, occurrence.Status);
            Assert.Equal(OccurrenceConfirmedBy.Manual, occurrence.ConfirmedBy);
            Assert.Equal(31000, (await GetTransaction(occurrence.TransactionId, cancellationToken)).Amount);
        }

        [Fact]
        public async Task Confirm_WhenOverdueWithTheAutoConfirmFailedMark_RemovesTheMark()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            // Arrange: mensual día 8 con confirmación automática, procesada tarde (el 10/12): Vencida con la marca
            var dueDate = new DateOnly(2026, 12, 8);
            var rule = await OccurrenceTestData.AddRule(
                _fixture,
                "Marcada a confirmar",
                new RecurrencePattern(RecurrenceFrequency.Monthly, new DateOnly(2026, 12, 1), DaysOfMonth: [8]),
                cancellationToken,
                autoConfirm: true);

            var command = new OccurrenceConfirmCommand
            {
                RecurringTransactionId = rule.Id,
                DueDate = dueDate,
                Amount = 25000,
                PaymentDate = Today,
                AccountId = rule.AccountId,
                CategoryId = rule.CategoryId,
                Description = rule.Description,
            };

            // Act
            var result = await _handler.Confirm(command, cancellationToken);

            // Assert: ya la resolvió el usuario
            Assert.True(result.IsEmpty);

            var occurrence = Assert.Single(await GetOccurrences(rule.Id, cancellationToken));
            Assert.Equal(OccurrenceStatus.Confirmed, occurrence.Status);
            Assert.Equal(OccurrenceConfirmedBy.Manual, occurrence.ConfirmedBy);
            Assert.False(occurrence.AutoConfirmFailed);
        }

        private static OccurrenceConfirmCommand ValidCommand(
            RecurringTransaction rule,
            Account account,
            Category category,
            DateOnly dueDate)
        {
            return new OccurrenceConfirmCommand
            {
                RecurringTransactionId = rule.Id,
                DueDate = dueDate,
                Amount = 25000,
                PaymentDate = Today,
                AccountId = account.Id,
                CategoryId = category.Id,
                Description = rule.Description,
            };
        }

        private async Task<(RecurringTransaction Rule, Account Account, Category Category)> AddRuleWithStoredOccurrences(
            string description,
            RecurrencePattern pattern,
            CancellationToken cancellationToken,
            bool isIncome = false,
            DateOnly? generatesFrom = null,
            bool storeDueOccurrences = true)
        {
            var account = await AddAccount($"Cuenta {description}", "ARS", cancellationToken);
            var category = await AddCategory($"Categoría {description}", isIncome, cancellationToken);

            var rule = new RecurringTransaction(
                account.Id, category.Id, description, 25000, pattern, generatesFrom ?? pattern.StartDate);

            _fixture.SmartPocketContext.AddEntity(rule);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            if (storeDueOccurrences)
            {
                await new DueOccurrenceProcessor(_fixture.SmartPocketContext)
                    .AddDueOccurrences(rule, Today, cancellationToken);
                await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);
            }

            return (rule, account, category);
        }

        private async Task<Account> AddAccount(string name, string currencyCode, CancellationToken cancellationToken)
        {
            var account = new Account(
                name: name,
                icon: new Icon("wallet", "#FFFFFF"),
                currencyCode: currencyCode,
                initialBalance: 0,
                includeInBalanceGlobal: true,
                isPrincipal: false);

            _fixture.SmartPocketContext.AddEntity(account);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            return account;
        }

        private async Task<Category> AddCategory(string name, bool isIncome, CancellationToken cancellationToken)
        {
            var category = new Category(name, new Icon("home", "#FFFFFF"), isIncome);

            _fixture.SmartPocketContext.AddEntity(category);
            await _fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            return category;
        }

        private async Task<List<RecurringTransactionOccurrence>> GetOccurrences(
            int ruleId,
            CancellationToken cancellationToken)
        {
            _fixture.SmartPocketContext.DiscardAllChanges();

            return await _fixture.SmartPocketContext.Query<RecurringTransactionOccurrence>()
                .AsNoTracking()
                .Where(x => x.RecurringTransactionId == ruleId)
                .OrderBy(x => x.DueDate)
                .ToListAsync(cancellationToken);
        }

        private async Task<Transaction> GetTransaction(int? transactionId, CancellationToken cancellationToken)
        {
            Assert.NotNull(transactionId);

            return await _fixture.SmartPocketContext.Query<Transaction>()
                .AsNoTracking()
                .SingleAsync(x => x.Id == transactionId, cancellationToken);
        }
    }
}
