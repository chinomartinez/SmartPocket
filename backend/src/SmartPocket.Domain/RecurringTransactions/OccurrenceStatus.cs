namespace SmartPocket.Domain.RecurringTransactions
{
    /// <summary>
    /// Estado de una ocurrencia. Programada no se guarda: se calcula desde el calendario.
    /// "Vencida" no es un estado: es la etiqueta de una Pendiente con fecha anterior a hoy.
    /// </summary>
    public enum OccurrenceStatus
    {
        Scheduled = 1,
        Pending = 2,
        Confirmed = 3,
        Skipped = 4
    }
}
