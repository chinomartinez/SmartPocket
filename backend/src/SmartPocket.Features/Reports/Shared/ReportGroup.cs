using System.Linq.Expressions;
using SmartPocket.Domain.Transactions;

namespace SmartPocket.Features.Reports.Shared
{
    /// <summary>
    /// Clase de un grupo del desglose. "Transferencias" y "Tarjeta de crédito" salen del origen de la
    /// transacción: no son categorías guardadas.
    /// </summary>
    public enum ReportGroupKind
    {
        /// <summary>
        /// Una categoría: sus transacciones manuales y las de sus ocurrencias.
        /// </summary>
        Category = 0,
        Transfers = 1,

        /// <summary>
        /// Los pagos de resumen, sin los consumos.
        /// </summary>
        CreditCard = 2
    }

    /// <summary>
    /// Identifica a un grupo del desglose: su clase y, solo si es una categoría, su id.
    /// </summary>
    public class ReportGroup
    {
        /// <summary>
        /// El grupo al que pertenece una transacción de las que cuentan
        /// (<see cref="ReportTransactions.QueryCounted"/>). Cada una va a uno solo.
        /// </summary>
        public static readonly Expression<Func<Transaction, ReportGroup>> Of = x => new ReportGroup
        {
            Kind = x.TransactionSourceId == TransactionSourceType.Transfer ? ReportGroupKind.Transfers
                : x.TransactionSourceId == TransactionSourceType.CreditCardStatementPayment ? ReportGroupKind.CreditCard
                : ReportGroupKind.Category,
            CategoryId = x.CategoryId,
        };

        public ReportGroupKind Kind { get; set; }

        public int? CategoryId { get; set; }

        /// <summary>
        /// Las transacciones del grupo, entre las que cuentan: las mismas que <see cref="Of"/> asigna a él.
        /// Una categoría se busca solo por su id, porque las transferencias y los pagos de resumen no
        /// tienen.
        /// </summary>
        public Expression<Func<Transaction, bool>> Contains()
        {
            var categoryId = CategoryId;

            return Kind switch
            {
                ReportGroupKind.Transfers => x => x.TransactionSourceId == TransactionSourceType.Transfer,
                ReportGroupKind.CreditCard =>
                    x => x.TransactionSourceId == TransactionSourceType.CreditCardStatementPayment,
                _ => x => x.CategoryId == categoryId,
            };
        }
    }
}
