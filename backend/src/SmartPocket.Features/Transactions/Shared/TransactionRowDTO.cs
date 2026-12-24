using System.Text.Json.Serialization;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Shared.Icons;

namespace SmartPocket.Features.Transactions.Shared
{
    /// <summary>
    /// Fila de transacción de la lista de Transacciones y de los recientes del dashboard.
    /// Lleva su origen y los datos del dueño de ese origen; la manual no tiene dueño.
    /// </summary>
    public class TransactionRowDTO
    {
        public int Id { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter<TransactionSourceType>))]
        public TransactionSourceType Origin { get; set; }

        public TransactionRowAccountDTO Account { get; set; } = default!;

        /// <summary>
        /// Solo la tienen las transacciones manuales y las de una ocurrencia.
        /// </summary>
        public TransactionRowCategoryDTO? Category { get; set; }

        /// <summary>
        /// El dueño de una transacción de una ocurrencia. Solo la tienen las de ese origen.
        /// </summary>
        public TransactionRowOccurrenceDTO? Occurrence { get; set; }

        /// <summary>
        /// La dueña de una transacción de una transferencia. Solo la tienen las de ese origen.
        /// </summary>
        public TransactionRowTransferDTO? Transfer { get; set; }

        /// <summary>
        /// El dueño de una transacción de un pago de resumen. Solo la tienen las de ese origen.
        /// </summary>
        public TransactionRowStatementPaymentDTO? StatementPayment { get; set; }

        public string? Description { get; set; }

        public DateOnly EffectiveDate { get; set; }

        public bool IsIncome { get; set; }

        public MoneyDTO Money { get; set; } = default!;
    }

    public class TransactionRowAccountDTO
    {
        public int Id { get; set; }
        public string Name { get; set; } = default!;
        public IconDTO Icon { get; set; } = default!;
    }

    public class TransactionRowCategoryDTO
    {
        public int Id { get; set; }
        public string Name { get; set; } = default!;
        public bool IsIncome { get; set; }
        public IconDTO Icon { get; set; } = default!;
    }

    /// <summary>
    /// Una ocurrencia se identifica por regla + vencimiento (ADR-0004).
    /// </summary>
    public class TransactionRowOccurrenceDTO
    {
        public int RecurringTransactionId { get; set; }
        public DateOnly DueDate { get; set; }
    }

    public class TransactionRowTransferDTO
    {
        public int Id { get; set; }

        /// <summary>
        /// La cuenta del otro lado: la de destino en el gasto y la de origen en el ingreso.
        /// </summary>
        public TransactionRowAccountDTO OtherAccount { get; set; } = default!;
    }

    /// <summary>
    /// El resumen pagado y su tarjeta: el pago se edita desde ahí.
    /// </summary>
    public class TransactionRowStatementPaymentDTO
    {
        public int CreditCardId { get; set; }
        public string CreditCardName { get; set; } = default!;
        public int StatementId { get; set; }
        public string StatementDescription { get; set; } = default!;
    }
}
