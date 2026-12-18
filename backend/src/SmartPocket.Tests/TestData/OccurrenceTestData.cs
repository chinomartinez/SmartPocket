using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.Cancel;
using SmartPocket.Features.RecurringTransactions.ConfirmOccurrence;
using SmartPocket.Features.RecurringTransactions.Delete;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.RecurringTransactions.SkipOccurrence;
using SmartPocket.Features.RecurringTransactions.UndoOccurrence;
using SmartPocket.SharedKernel.Errors;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.TestData
{
    /// <summary>
    /// Preparativos de los tests de integración de las acciones sobre una ocurrencia (confirmar,
    /// omitir y deshacer). Hoy es <see cref="RecurringTestData.Today"/>.
    /// </summary>
    internal static class OccurrenceTestData
    {
        /// <summary>
        /// Crea una regla de 25000 con su propia cuenta y categoría. Por defecto guarda los
        /// vencimientos que ya llegaron, como lo haría el job: Pendientes o, con confirmación
        /// automática, Confirmada la de hoy y Pendientes con la marca las anteriores.
        /// </summary>
        public static async Task<RecurringTransaction> AddRule(
            IntegrationTestFixture fixture,
            string description,
            RecurrencePattern pattern,
            CancellationToken cancellationToken,
            DateOnly? generatesFrom = null,
            bool storeDueOccurrences = true,
            bool autoConfirm = false)
        {
            var context = fixture.SmartPocketContext;

            var account = await RecurringTestData.AddAccount(fixture, $"Cuenta {description}", cancellationToken);
            var category = await RecurringTestData.AddCategory(fixture, $"Categoría {description}", cancellationToken);

            var rule = new RecurringTransaction(
                account.Id, category.Id, description, 25000, pattern, generatesFrom ?? pattern.StartDate, autoConfirm);

            context.AddEntity(rule);
            await context.SaveChangesAsync(cancellationToken);

            if (storeDueOccurrences)
            {
                await new DueOccurrenceProcessor(context).AddDueOccurrences(rule, RecurringTestData.Today, cancellationToken);
                await context.SaveChangesAsync(cancellationToken);
            }

            return rule;
        }

        /// <summary>
        /// Guarda las reglas tal como vienen y, como lo haría el job, los vencimientos que ya
        /// llegaron a <paramref name="today"/>.
        /// </summary>
        public static async Task AddRulesWithDueOccurrences(
            IntegrationTestFixture fixture,
            DateOnly today,
            CancellationToken cancellationToken,
            params RecurringTransaction[] rules)
        {
            var context = fixture.SmartPocketContext;

            foreach (var rule in rules)
                context.AddEntity(rule);

            await context.SaveChangesAsync(cancellationToken);

            var processor = new DueOccurrenceProcessor(context);

            foreach (var rule in rules)
                await processor.AddDueOccurrences(rule, today, cancellationToken);

            await context.SaveChangesAsync(cancellationToken);
        }

        /// <summary>
        /// Confirma la ocurrencia a mano, por defecto con un pago de 26000 hecho hoy, con la cuenta y
        /// la categoría de la regla. Devuelve el id de la transacción.
        /// </summary>
        /// <param name="now">El momento de la confirmación; por defecto <see cref="RecurringTestData.Now"/>.</param>
        public static async Task<int> Confirm(
            IntegrationTestFixture fixture,
            RecurringTransaction rule,
            DateOnly dueDate,
            CancellationToken cancellationToken,
            decimal amount = 26000,
            DateOnly? paymentDate = null,
            int? accountId = null,
            DateTimeOffset? now = null)
        {
            var context = fixture.SmartPocketContext;
            var userClock = TestUserClock.At(now ?? RecurringTestData.Now);
            var handler = new OccurrenceConfirmCommandHandler(
                context,
                new OccurrenceConfirmCommandValidator(context, userClock),
                userClock);

            var errors = await handler.Confirm(new OccurrenceConfirmCommand
            {
                RecurringTransactionId = rule.Id,
                DueDate = dueDate,
                Amount = amount,
                PaymentDate = paymentDate ?? userClock.Today(),
                AccountId = accountId ?? rule.AccountId,
                CategoryId = rule.CategoryId,
                Description = rule.Description,
            }, cancellationToken);

            ThrowIfFailed("confirmar", errors);

            var occurrences = await GetOccurrences(fixture, rule.Id, cancellationToken);

            return occurrences.Single(x => x.DueDate == dueDate).TransactionId!.Value;
        }

        /// <summary>
        /// Deshace la ocurrencia.
        /// </summary>
        public static async Task Undo(
            IntegrationTestFixture fixture,
            RecurringTransaction rule,
            DateOnly dueDate,
            CancellationToken cancellationToken)
        {
            var context = fixture.SmartPocketContext;
            var handler = new OccurrenceUndoCommandHandler(
                context,
                new OccurrenceUndoCommandValidator(context),
                TestUserClock.At(RecurringTestData.Now));

            var errors = await handler.Undo(new OccurrenceUndoCommand
            {
                RecurringTransactionId = rule.Id,
                DueDate = dueDate,
            }, cancellationToken);

            ThrowIfFailed("deshacer", errors);
        }

        /// <summary>
        /// Omite la ocurrencia.
        /// </summary>
        /// <param name="now">El momento en que se omite; por defecto <see cref="RecurringTestData.Now"/>.</param>
        public static async Task Skip(
            IntegrationTestFixture fixture,
            RecurringTransaction rule,
            DateOnly dueDate,
            CancellationToken cancellationToken,
            DateTimeOffset? now = null)
        {
            var context = fixture.SmartPocketContext;
            var handler = new OccurrenceSkipCommandHandler(
                context,
                new OccurrenceSkipCommandValidator(context),
                TestUserClock.At(now ?? RecurringTestData.Now));

            var errors = await handler.Skip(new OccurrenceSkipCommand
            {
                RecurringTransactionId = rule.Id,
                DueDate = dueDate,
            }, cancellationToken);

            ThrowIfFailed("omitir", errors);
        }

        /// <summary>
        /// Cancela la regla, por defecto hoy. Con <paramref name="now"/> en el pasado, guarda los
        /// vencimientos que llegaron hasta ese día y la cancela ese día.
        /// </summary>
        public static async Task Cancel(
            IntegrationTestFixture fixture,
            RecurringTransaction rule,
            CancellationToken cancellationToken,
            DateTimeOffset? now = null)
        {
            var context = fixture.SmartPocketContext;
            var handler = new RecurringTransactionCancelCommandHandler(
                context,
                new RecurringTransactionCancelCommandValidator(context),
                new DueOccurrenceProcessor(context),
                TestUserClock.At(now ?? RecurringTestData.Now));

            var errors = await handler.Cancel(
                new RecurringTransactionCancelCommand { RecurringTransactionId = rule.Id },
                cancellationToken);

            ThrowIfFailed("cancelar", errors);
        }

        /// <summary>
        /// Elimina la regla; por defecto conserva sus pagos como transacciones manuales.
        /// </summary>
        public static async Task DeleteRule(
            IntegrationTestFixture fixture,
            RecurringTransaction rule,
            CancellationToken cancellationToken,
            bool deleteTransactions = false)
        {
            var context = fixture.SmartPocketContext;
            context.DiscardAllChanges();

            var handler = new RecurringTransactionDeleteCommandHandler(
                context,
                new RecurringTransactionDeleteCommandValidator(context));

            var errors = await handler.Delete(new RecurringTransactionDeleteCommand
            {
                RecurringTransactionId = rule.Id,
                DeleteTransactions = deleteTransactions,
            }, cancellationToken);

            ThrowIfFailed("eliminar la regla", errors);
        }

        /// <summary>
        /// Cambia el fin de la regla directo en la base, como si se hubiera editado: lo guardado
        /// no se toca. Devuelve la regla leída de nuevo.
        /// </summary>
        public static async Task<RecurringTransaction> SetEndDate(
            IntegrationTestFixture fixture,
            int ruleId,
            DateOnly endDate,
            CancellationToken cancellationToken)
        {
            var context = fixture.SmartPocketContext;
            context.DiscardAllChanges();

            await context.Query<RecurringTransaction>()
                .Where(x => x.Id == ruleId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.EndDate, endDate), cancellationToken);

            return await context.Query<RecurringTransaction>()
                .AsNoTracking()
                .SingleAsync(x => x.Id == ruleId, cancellationToken);
        }

        /// <summary>
        /// Las ocurrencias guardadas de la regla, por fecha, leídas de nuevo de la base.
        /// </summary>
        public static async Task<List<RecurringTransactionOccurrence>> GetOccurrences(
            IntegrationTestFixture fixture,
            int ruleId,
            CancellationToken cancellationToken)
        {
            fixture.SmartPocketContext.DiscardAllChanges();

            return await fixture.SmartPocketContext.Query<RecurringTransactionOccurrence>()
                .AsNoTracking()
                .Where(x => x.RecurringTransactionId == ruleId)
                .OrderBy(x => x.DueDate)
                .ToListAsync(cancellationToken);
        }

        /// <summary>
        /// La transacción, también si se eliminó (soft delete).
        /// </summary>
        public static async Task<Transaction?> FindTransactionIncludingDeleted(
            IntegrationTestFixture fixture,
            int transactionId,
            CancellationToken cancellationToken)
        {
            return await fixture.SmartPocketContext.Query<Transaction>()
                .IgnoreQueryFilters()
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == transactionId, cancellationToken);
        }

        // Un preparativo que falla corta el test con el motivo, sin asserts en el Arrange.
        private static void ThrowIfFailed(string action, ErrorDetailList errors)
        {
            if (!errors.IsEmpty)
                throw new InvalidOperationException($"No se pudo {action}: {string.Join(" ", errors.Select(x => x.Message))}");
        }
    }
}
