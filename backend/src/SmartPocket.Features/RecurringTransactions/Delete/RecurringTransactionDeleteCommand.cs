namespace SmartPocket.Features.RecurringTransactions.Delete
{
    /// <summary>
    /// Eliminar una regla (H27).
    /// </summary>
    public class RecurringTransactionDeleteCommand
    {
        public int RecurringTransactionId { get; set; }

        /// <summary>
        /// Qué pasa con los pagos registrados: false, se conservan como transacciones manuales;
        /// true, se eliminan también y cambian los saldos.
        /// </summary>
        public bool DeleteTransactions { get; set; }
    }
}
