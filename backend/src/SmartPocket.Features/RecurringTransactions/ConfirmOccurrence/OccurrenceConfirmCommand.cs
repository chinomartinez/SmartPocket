using SmartPocket.Features.RecurringTransactions.Shared;

namespace SmartPocket.Features.RecurringTransactions.ConfirmOccurrence
{
    /// <summary>
    /// Confirmar una ocurrencia con los datos del pago real. La ocurrencia se identifica por
    /// regla + vencimiento, así funciona igual para una Programada (sin fila) que para una guardada.
    /// </summary>
    public class OccurrenceConfirmCommand : IOccurrencePaymentFields
    {
        public int RecurringTransactionId { get; set; }

        /// <summary>
        /// Vencimiento: identidad de la ocurrencia.
        /// </summary>
        public DateOnly DueDate { get; set; }

        public decimal Amount { get; set; }

        /// <summary>
        /// Fecha de pago: la de la transacción. No puede ser posterior a hoy.
        /// </summary>
        public DateOnly PaymentDate { get; set; }

        public int AccountId { get; set; }

        /// <summary>
        /// Del mismo tipo (ingreso o gasto) que la categoría de la copia (H26).
        /// </summary>
        public int CategoryId { get; set; }

        public string Description { get; set; } = default!;
    }
}
