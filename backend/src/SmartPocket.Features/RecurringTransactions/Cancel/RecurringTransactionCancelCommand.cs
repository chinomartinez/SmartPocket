namespace SmartPocket.Features.RecurringTransactions.Cancel
{
    /// <summary>
    /// Cancelar una regla: deja de generar fechas posteriores a hoy (H9).
    /// </summary>
    public class RecurringTransactionCancelCommand
    {
        public int RecurringTransactionId { get; set; }
    }
}
