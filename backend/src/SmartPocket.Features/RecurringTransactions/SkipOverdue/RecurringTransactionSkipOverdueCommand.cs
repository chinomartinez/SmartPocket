namespace SmartPocket.Features.RecurringTransactions.SkipOverdue
{
    /// <summary>
    /// Omitir todas las vencidas de una regla: sus Pendientes con fecha anterior a hoy.
    /// </summary>
    public class RecurringTransactionSkipOverdueCommand
    {
        public int RecurringTransactionId { get; set; }
    }
}
