namespace SmartPocket.Domain.RecurringTransactions
{
    /// <summary>
    /// Quién confirmó una ocurrencia: el usuario o la confirmación automática.
    /// </summary>
    public enum OccurrenceConfirmedBy
    {
        Manual = 1,
        Automatic = 2
    }
}
