namespace SmartPocket.Features.RecurringTransactions.Shared
{
    /// <summary>
    /// Datos del pago de una ocurrencia que comparten confirmarla y editar su transacción (H22, H25).
    /// La ocurrencia se identifica por regla + vencimiento.
    /// </summary>
    public interface IOccurrencePaymentFields
    {
        int RecurringTransactionId { get; }

        DateOnly DueDate { get; }

        decimal Amount { get; }

        /// <summary>
        /// Fecha de pago: la de la transacción. No puede ser posterior a hoy.
        /// </summary>
        DateOnly PaymentDate { get; }

        int AccountId { get; }

        /// <summary>
        /// Del mismo tipo (ingreso o gasto) que la categoría de la copia (H26).
        /// </summary>
        int CategoryId { get; }

        string Description { get; }
    }
}
