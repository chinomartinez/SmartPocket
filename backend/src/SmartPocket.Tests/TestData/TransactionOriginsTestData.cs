using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.CreditCards;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Domain.Transfers;
using SmartPocket.Tests.Infrastructures;

namespace SmartPocket.Tests.TestData
{
    /// <summary>
    /// Escenario de Transacciones, los recientes y los ingresos y gastos del mes: una cuenta con
    /// una transacción de cada origen. Usa la fecha de hoy en UTC, la misma que usa la tarjeta del mes.
    /// </summary>
    internal static class TransactionOriginsTestData
    {
        public const decimal ManualExpenseAmount = 1000;
        public const decimal ManualIncomeAmount = 2000;
        public const decimal PreviousMonthManualExpenseAmount = 300;
        public const decimal OccurrenceAmount = 25000;
        public const decimal PreviousMonthOccurrenceAmount = 4000;
        public const decimal TransferAmount = 40000;
        public const decimal StatementPaymentAmount = 50000;
        public const decimal SystemAdjustmentAmount = 70000;

        /// <summary>
        /// Las transacciones del escenario. <see cref="Account"/> tiene todos los orígenes;
        /// <see cref="OtherAccount"/> es el destino de la transferencia.
        /// </summary>
        public sealed record Scenario(
            Account Account,
            Account OtherAccount,
            Category ExpenseCategory,
            Category IncomeCategory,
            DateOnly Today,
            Transaction ManualExpense,
            Transaction ManualIncome,
            Transaction PreviousMonthManualExpense,
            ConfirmedOccurrence Occurrence,
            ConfirmedOccurrence PreviousMonthOccurrence,
            Transfer Transfer,
            PaidStatement PaidStatement,
            Transaction SystemAdjustment)
        {
            public DateOnly MonthStart => new(Today.Year, Today.Month, 1);
            public DateOnly MonthEnd => MonthStart.AddMonths(1).AddDays(-1);
        }

        /// <summary>
        /// Una ocurrencia confirmada, con su regla y su transacción. El vencimiento es posterior a la
        /// fecha de pago, para que un test no confunda uno con otra.
        /// </summary>
        public sealed record ConfirmedOccurrence(RecurringTransaction Rule, DateOnly DueDate, int TransactionId);

        /// <summary>
        /// Un resumen pagado, con su tarjeta y la transacción del pago.
        /// </summary>
        public sealed record PaidStatement(CreditCard CreditCard, CreditCardStatement Statement, int TransactionId);

        /// <summary>
        /// Crea dos cuentas y, en la primera, este mes: un gasto y un ingreso manuales, el pago de
        /// una ocurrencia, una transferencia a la segunda, un pago de resumen y un ajuste de
        /// sistema. Además, un gasto manual y el pago de una ocurrencia en el mes anterior.
        /// </summary>
        public static async Task<Scenario> AddOneOfEachOrigin(
            IntegrationTestFixture fixture,
            string name,
            CancellationToken cancellationToken)
        {
            var context = fixture.SmartPocketContext;
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            var account = await RecurringTestData.AddAccount(fixture, $"{name} caja", cancellationToken);
            var otherAccount = await RecurringTestData.AddAccount(fixture, $"{name} broker", cancellationToken);

            var expenseCategory = new Category($"{name} gastos", new Icon("cart", "#FFFFFF"), isIncome: false);
            var incomeCategory = new Category($"{name} sueldo", new Icon("cash", "#FFFFFF"), isIncome: true);
            context.AddEntity(expenseCategory);
            context.AddEntity(incomeCategory);
            await context.SaveChangesAsync(cancellationToken);

            var manualExpense = Transaction.CreateAsManualEntry(
                account.Id, expenseCategory.Id, ManualExpenseAmount, today, isIncome: false, "Supermercado");
            var manualIncome = Transaction.CreateAsManualEntry(
                account.Id, incomeCategory.Id, ManualIncomeAmount, today, isIncome: true, "Sueldo");
            var previousMonthManualExpense = Transaction.CreateAsManualEntry(
                account.Id, expenseCategory.Id, PreviousMonthManualExpenseAmount, today.AddMonths(-1),
                isIncome: false, "Verdulería");
            var systemAdjustment = Transaction.CreateAsSystemAdjustment(
                account.Id, SystemAdjustmentAmount, "Ajuste de saldo");
            var transfer = new Transfer(account.Id, otherAccount.Id, TransferAmount, today, "Inversión");

            context.AddEntity(manualExpense);
            context.AddEntity(manualIncome);
            context.AddEntity(previousMonthManualExpense);
            context.AddEntity(systemAdjustment);
            context.AddEntity(transfer);
            await context.SaveChangesAsync(cancellationToken);

            var paidStatement = await AddPaidStatement(fixture, account, name, today, cancellationToken);
            var occurrence = await AddConfirmedOccurrence(
                fixture, account, expenseCategory, OccurrenceAmount, today, cancellationToken);
            var previousMonthOccurrence = await AddConfirmedOccurrence(
                fixture, account, expenseCategory, PreviousMonthOccurrenceAmount, today.AddMonths(-1), cancellationToken);

            await EnsureEveryOrigin(fixture, account, cancellationToken);

            return new Scenario(
                account, otherAccount, expenseCategory, incomeCategory, today,
                manualExpense, manualIncome, previousMonthManualExpense,
                occurrence, previousMonthOccurrence, transfer, paidStatement, systemAdjustment);
        }

        /// <summary>
        /// Comprueba que la cuenta quedó con una transacción de cada origen, para que un test que
        /// espera que un origen no se muestre no pase porque faltó crearlo.
        /// </summary>
        private static async Task EnsureEveryOrigin(
            IntegrationTestFixture fixture,
            Account account,
            CancellationToken cancellationToken)
        {
            var origins = await fixture.SmartPocketContext.Query<Transaction>()
                .Where(x => x.AccountId == account.Id)
                .Select(x => x.TransactionSourceId)
                .Distinct()
                .ToListAsync(cancellationToken);

            TransactionSourceType[] expected =
            [
                TransactionSourceType.ManualEntry,
                TransactionSourceType.RecurringTransaction,
                TransactionSourceType.Transfer,
                TransactionSourceType.CreditCardStatementPayment,
                TransactionSourceType.SystemAdjustment,
            ];

            if (!expected.All(origins.Contains))
                throw new InvalidOperationException(
                    $"El escenario no tiene todos los orígenes: {string.Join(", ", origins)}.");
        }

        private static async Task<PaidStatement> AddPaidStatement(
            IntegrationTestFixture fixture,
            Account account,
            string name,
            DateOnly today,
            CancellationToken cancellationToken)
        {
            var context = fixture.SmartPocketContext;

            var creditCard = new CreditCard(
                $"{name} Visa", new Icon("card", "#FFFFFF"), "ARS", 1_000_000,
                new DayRange(20, 25), new DayRange(1, 10));
            context.AddEntity(creditCard);
            await context.SaveChangesAsync(cancellationToken);

            var statement = new CreditCardStatement(creditCard.Id, "Resumen del mes", today, today.AddDays(10));
            context.AddEntity(statement);
            await context.SaveChangesAsync(cancellationToken);

            var payment = new CreditCardStatementPayment(statement.Id, account.Id, StatementPaymentAmount, today, "ARS");
            context.AddEntity(payment);
            await context.SaveChangesAsync(cancellationToken);

            return new PaidStatement(creditCard, statement, payment.TransactionId);
        }

        /// <summary>
        /// Paga por adelantado, en <paramref name="paymentDate"/>, la única ocurrencia de una regla que
        /// vence 3 días después. Se confirma al mediodía UTC de ese día, que es el mismo día para el
        /// usuario, así que el pago cae siempre en el mes que espera el test.
        /// </summary>
        private static async Task<ConfirmedOccurrence> AddConfirmedOccurrence(
            IntegrationTestFixture fixture,
            Account account,
            Category category,
            decimal amount,
            DateOnly paymentDate,
            CancellationToken cancellationToken)
        {
            var context = fixture.SmartPocketContext;
            var dueDate = paymentDate.AddDays(3);

            var rule = new RecurringTransaction(
                account.Id, category.Id, "Netflix", amount,
                new RecurrencePattern(RecurrenceFrequency.Once, dueDate), paymentDate);
            context.AddEntity(rule);
            await context.SaveChangesAsync(cancellationToken);

            var transactionId = await OccurrenceTestData.Confirm(
                fixture, rule, dueDate, cancellationToken,
                amount: amount,
                now: new DateTimeOffset(paymentDate, new TimeOnly(12, 0), TimeSpan.Zero));

            return new ConfirmedOccurrence(rule, dueDate, transactionId);
        }
    }
}
