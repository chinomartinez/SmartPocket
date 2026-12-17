namespace SmartPocket.Features.RecurringTransactions.UndoOccurrence
{
    /// <summary>
    /// Deshacer una ocurrencia Confirmada u Omitida. Se identifica por regla + vencimiento.
    /// </summary>
    public class OccurrenceUndoCommand
    {
        public int RecurringTransactionId { get; set; }

        /// <summary>
        /// Vencimiento: identidad de la ocurrencia.
        /// </summary>
        public DateOnly DueDate { get; set; }
    }
}
