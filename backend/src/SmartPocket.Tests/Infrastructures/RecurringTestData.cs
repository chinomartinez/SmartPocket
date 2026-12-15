using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.RecurringTransactions.ConfirmOccurrence;

namespace SmartPocket.Tests.Infrastructures
{
    /// <summary>
    /// Datos de prueba de reglas recurrentes para los tests de integración de otras features.
    /// </summary>
    internal static class RecurringTestData
    {
        // Hoy: jueves 2026-12-10 en Buenos Aires
        public static readonly DateTimeOffset Now = new(2026, 12, 10, 15, 0, 0, TimeSpan.Zero);
        public static readonly DateOnly Today = new(2026, 12, 10);

        public static async Task<Account> AddAccount(
            IntegrationTestFixture fixture,
            string name,
            CancellationToken cancellationToken)
        {
            var account = new Account(
                name: name,
                icon: new Icon("wallet", "#FFFFFF"),
                currencyCode: "ARS",
                initialBalance: 0,
                includeInBalanceGlobal: true,
                isPrincipal: false);

            fixture.SmartPocketContext.AddEntity(account);
            await fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            return account;
        }

        public static async Task<Category> AddCategory(
            IntegrationTestFixture fixture,
            string name,
            CancellationToken cancellationToken)
        {
            var category = new Category(name, new Icon("home", "#FFFFFF"), isIncome: false);

            fixture.SmartPocketContext.AddEntity(category);
            await fixture.SmartPocketContext.SaveChangesAsync(cancellationToken);

            return category;
        }

        /// <summary>
        /// Crea una regla de gasto que vence hoy y confirma ese vencimiento por adelantado.
        /// Devuelve la regla y la transacción de la ocurrencia.
        /// </summary>
        public static async Task<(RecurringTransaction Rule, Transaction Transaction)> AddConfirmedOccurrence(
            IntegrationTestFixture fixture,
            Account account,
            Category category,
            string description,
            CancellationToken cancellationToken)
        {
            var context = fixture.SmartPocketContext;

            var rule = new RecurringTransaction(
                account.Id, category.Id, description, 25000,
                new RecurrencePattern(RecurrenceFrequency.Once, Today), Today);

            context.AddEntity(rule);
            await context.SaveChangesAsync(cancellationToken);

            var userClock = TestUserClock.At(Now);
            var handler = new OccurrenceConfirmCommandHandler(
                context,
                new OccurrenceConfirmCommandValidator(context, userClock),
                userClock);

            var errors = await handler.Confirm(new OccurrenceConfirmCommand
            {
                RecurringTransactionId = rule.Id,
                DueDate = Today,
                Amount = 25000,
                PaymentDate = Today,
                AccountId = account.Id,
                CategoryId = category.Id,
                Description = description,
            }, cancellationToken);

            if (!errors.IsEmpty)
                throw new InvalidOperationException($"No se pudo confirmar: {string.Join(" ", errors.Select(x => x.Message))}");

            var transactionId = await context.Query<RecurringTransactionOccurrence>()
                .Where(x => x.RecurringTransactionId == rule.Id)
                .Select(x => x.TransactionId)
                .SingleAsync(cancellationToken);

            var transaction = await context.Query<Transaction>()
                .SingleAsync(x => x.Id == transactionId, cancellationToken);

            return (rule, transaction);
        }
    }
}
