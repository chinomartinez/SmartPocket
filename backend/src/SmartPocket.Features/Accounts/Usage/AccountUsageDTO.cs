namespace SmartPocket.Features.Accounts.Usage
{
    /// <summary>
    /// Lo que usa una cuenta. Una cuenta en uso no se puede eliminar.
    /// </summary>
    public class AccountUsageDTO
    {
        /// <summary>
        /// Transacciones de cualquier origen (manuales, transferencias, pagos de resumen y de
        /// recurrentes), salvo los ajustes del sistema, que se eliminan con la cuenta.
        /// </summary>
        public int TransactionCount { get; init; }

        public int RecurringTransactionCount { get; init; }

        /// <summary>
        /// Ocurrencias guardadas cuya copia de la plantilla usa la cuenta, de reglas que hoy usan otra.
        /// </summary>
        public int OccurrenceCount { get; init; }

        public bool IsInUse => TransactionCount + RecurringTransactionCount + OccurrenceCount > 0;
    }
}
