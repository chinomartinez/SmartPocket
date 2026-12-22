namespace SmartPocket.Features.Categories.Usage
{
    /// <summary>
    /// Lo que usa una categoría. Una categoría en uso no se puede eliminar.
    /// </summary>
    public class CategoryUsageDTO
    {
        public int TransactionCount { get; init; }

        public int RecurringTransactionCount { get; init; }

        /// <summary>
        /// Ocurrencias guardadas cuya copia de la plantilla usa la categoría, de reglas que hoy usan otra.
        /// </summary>
        public int OccurrenceCount { get; init; }

        public int CreditCardPurchaseCount { get; init; }

        public int CreditCardSubscriptionCount { get; init; }

        public bool IsInUse => TransactionCount + RecurringTransactionCount + OccurrenceCount
            + CreditCardPurchaseCount + CreditCardSubscriptionCount > 0;
    }
}
