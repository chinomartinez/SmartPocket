namespace SmartPocket.Features.RecurringTransactions.SkipOccurrence
{
    /// <summary>
    /// Omitir una ocurrencia: no se pagó ni se cobró. Se identifica por regla + vencimiento, así
    /// funciona igual para una Programada (sin fila) que para una guardada. No hay motivo (C6).
    /// </summary>
    public class OccurrenceSkipCommand
    {
        public int RecurringTransactionId { get; set; }

        /// <summary>
        /// Vencimiento: identidad de la ocurrencia.
        /// </summary>
        public DateOnly DueDate { get; set; }
    }
}
