namespace SmartPocket.Features.RecurringTransactions.ConfirmOccurrence
{
    /// <summary>
    /// Body de confirmar una ocurrencia: el pago real. La ocurrencia (regla + vencimiento) va en la ruta.
    /// </summary>
    public record OccurrenceConfirmRequest(
        decimal Amount,
        DateOnly PaymentDate,
        int AccountId,
        int CategoryId,
        string Description);
}
