namespace SmartPocket.Domain.RecurringTransactions
{
    /// <summary>
    /// Estado de una regla. Solo se guarda la cancelación: el resto se calcula con la línea de tiempo (C7).
    /// </summary>
    public enum RecurringTransactionStatus
    {
        /// <summary>
        /// Le queda alguna ocurrencia Programada o Pendiente.
        /// </summary>
        Active = 1,

        /// <summary>
        /// No le queda nada por resolver, aunque tenga pagos con fecha futura.
        /// </summary>
        Finished = 2,

        /// <summary>
        /// Tiene fecha de cancelación: no genera fechas posteriores. Es el único estado que se guarda.
        /// </summary>
        Cancelled = 3
    }
}
