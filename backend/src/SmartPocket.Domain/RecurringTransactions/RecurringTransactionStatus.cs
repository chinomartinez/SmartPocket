namespace SmartPocket.Domain.RecurringTransactions
{
    /// <summary>
    /// Estado de una regla. No se guarda: se calcula con la línea de tiempo (C7).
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
        Finished = 2
    }
}
