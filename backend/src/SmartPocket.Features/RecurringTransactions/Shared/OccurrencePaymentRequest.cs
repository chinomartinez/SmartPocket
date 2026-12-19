namespace SmartPocket.Features.RecurringTransactions.Shared
{
    /// <summary>
    /// Body de confirmar una ocurrencia y de editar su transacción: el pago real. La ocurrencia
    /// (regla + vencimiento) va en la ruta.
    /// </summary>
    public record OccurrencePaymentRequest(
        decimal Amount,
        DateOnly PaymentDate,
        int AccountId,
        int CategoryId,
        string Description);
}
