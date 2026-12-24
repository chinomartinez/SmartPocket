using System.Linq.Expressions;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.CreditCards;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Domain.Transfers;
using SmartPocket.Features.Shared.Icons;
using SmartPocket.Persistence;

namespace SmartPocket.Features.Transactions.Shared
{
    /// <summary>
    /// Lo que comparten la lista de Transacciones, los recientes y los ingresos y gastos del mes.
    /// </summary>
    public static class TransactionRows
    {
        /// <summary>
        /// Qué transacciones se muestran en la lista y los recientes y cuáles suman los ingresos y
        /// gastos del mes. Es la misma regla en las tres: todas menos los ajustes de sistema, que no
        /// son ingresos ni gastos.
        /// </summary>
        public static readonly Expression<Func<Transaction, bool>> IsShown =
            x => x.TransactionSourceId != TransactionSourceType.SystemAdjustment;

        /// <summary>
        /// Arma las filas con su dueño. La transacción no apunta a su dueño: son la ocurrencia, la
        /// transferencia y el pago de resumen los que guardan el id de su transacción, que es único, así que los joins no
        /// repiten filas. Las ocurrencias de una regla eliminada quedan afuera por su filtro global (H27).
        /// La transferencia lleva dos joins porque guarda dos transacciones: la de la cuenta de origen
        /// y la de la cuenta de destino. La otra cuenta es la del lado contrario al de la fila.
        /// La otra cuenta, el resumen y la tarjeta se traen con sus propios joins: leerlos desde la
        /// navegación del dueño los convierte en INNER JOIN y deja afuera las filas de los demás orígenes.
        /// </summary>
        public static IQueryable<TransactionRowDTO> SelectRows(
            this IQueryable<Transaction> transactions,
            ISmartPocketContext context)
        {
            return transactions
                .LeftJoin(
                    context.Query<RecurringTransactionOccurrence>(),
                    x => (int?)x.Id,
                    occurrence => occurrence.TransactionId,
                    (x, occurrence) => new { Transaction = x, Occurrence = occurrence })
                .LeftJoin(
                    context.Query<Transfer>(),
                    row => row.Transaction.Id,
                    transfer => transfer.OriginTransactionId,
                    (row, transfer) => new { row.Transaction, row.Occurrence, TransferOut = transfer })
                .LeftJoin(
                    context.Query<Transfer>(),
                    row => row.Transaction.Id,
                    transfer => transfer.DestinationTransactionId,
                    (row, transfer) => new { row.Transaction, row.Occurrence, row.TransferOut, TransferIn = transfer })
                .LeftJoin(
                    context.Query<Account>(),
                    row => row.TransferOut != null
                        ? (int?)row.TransferOut.DestinationTransaction.AccountId
                        : (int?)row.TransferIn!.OriginTransaction.AccountId,
                    account => (int?)account.Id,
                    (row, account) => new { row.Transaction, row.Occurrence, row.TransferOut, row.TransferIn, OtherAccount = account })
                .LeftJoin(
                    context.Query<CreditCardStatementPayment>(),
                    row => row.Transaction.Id,
                    payment => payment.TransactionId,
                    (row, payment) => new { row.Transaction, row.Occurrence, row.TransferOut, row.TransferIn, row.OtherAccount, StatementPayment = payment })
                .LeftJoin(
                    context.Query<CreditCardStatement>(),
                    row => (int?)row.StatementPayment!.CreditCardStatementId,
                    statement => (int?)statement.Id,
                    (row, statement) => new { row.Transaction, row.Occurrence, row.TransferOut, row.TransferIn, row.OtherAccount, Statement = statement })
                .LeftJoin(
                    context.Query<CreditCard>(),
                    row => (int?)row.Statement!.CreditCardId,
                    creditCard => (int?)creditCard.Id,
                    (row, creditCard) => new { row.Transaction, row.Occurrence, row.TransferOut, row.TransferIn, row.OtherAccount, row.Statement, CreditCard = creditCard })
                .Select(row => new TransactionRowDTO
                {
                    Id = row.Transaction.Id,
                    Origin = row.Transaction.TransactionSourceId,
                    Account = new TransactionRowAccountDTO
                    {
                        Id = row.Transaction.Account.Id,
                        Name = row.Transaction.Account.Name,
                        Icon = new IconDTO
                        {
                            Code = row.Transaction.Account.Icon.Code,
                            ColorHex = row.Transaction.Account.Icon.ColorHex,
                        },
                    },
                    Category = row.Transaction.CategoryId == null
                        ? null
                        : new TransactionRowCategoryDTO
                        {
                            Id = row.Transaction.Category.Id,
                            Name = row.Transaction.Category.Name,
                            IsIncome = row.Transaction.Category.IsIncome,
                            Icon = new IconDTO
                            {
                                Code = row.Transaction.Category.Icon.Code,
                                ColorHex = row.Transaction.Category.Icon.ColorHex,
                            },
                        },
                    Description = row.Transaction.Description,
                    EffectiveDate = row.Transaction.EffectiveDate,
                    IsIncome = row.Transaction.IsIncome,
                    Occurrence = row.Occurrence == null
                        ? null
                        : new TransactionRowOccurrenceDTO
                        {
                            RecurringTransactionId = row.Occurrence.RecurringTransactionId,
                            DueDate = row.Occurrence.DueDate,
                        },
                    Transfer = row.OtherAccount == null
                        ? null
                        : new TransactionRowTransferDTO
                        {
                            Id = row.TransferOut != null ? row.TransferOut.Id : row.TransferIn!.Id,
                            OtherAccount = new TransactionRowAccountDTO
                            {
                                Id = row.OtherAccount.Id,
                                Name = row.OtherAccount.Name,
                                Icon = new IconDTO
                                {
                                    Code = row.OtherAccount.Icon.Code,
                                    ColorHex = row.OtherAccount.Icon.ColorHex,
                                },
                            },
                        },
                    StatementPayment = row.Statement == null || row.CreditCard == null
                        ? null
                        : new TransactionRowStatementPaymentDTO
                        {
                            CreditCardId = row.CreditCard.Id,
                            CreditCardName = row.CreditCard.Name,
                            StatementId = row.Statement.Id,
                            StatementDescription = row.Statement.Description,
                        },
                    Money = new MoneyDTO
                    {
                        Amount = row.Transaction.Amount,
                        CurrencyCode = row.Transaction.Account.CurrencyCode,
                    },
                });
        }
    }
}
