namespace SmartPocket.Features.RecurringTransactions.History
{
    /// <summary>
    /// Período del historial de una regla, con el mismo filtro que Transacciones. Las dos fechas
    /// están incluidas.
    /// </summary>
    public class RecurringTransactionHistoryRequest
    {
        public DateOnly From { get; set; }

        public DateOnly To { get; set; }
    }

    /// <summary>
    /// Historial de una regla en un período.
    /// </summary>
    public class RecurringTransactionHistoryQuery : RecurringTransactionHistoryRequest
    {
        public int RecurringTransactionId { get; set; }
    }
}
