using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.Transactions;
using SmartPocket.SharedKernel.Entities;

namespace SmartPocket.Domain.RecurringTransactions
{
    /// <summary>
    /// Ocurrencia guardada de una regla (ADR-0004). Se identifica por regla + vencimiento: hay una
    /// sola por día. Guarda una copia de la plantilla (cuenta, categoría, descripción y monto
    /// planificado) del momento en que se guardó, que no cambia nunca (H24).
    /// <para>
    /// No se elimina con soft delete: deshacer una resuelta por adelantado borra la fila, y el
    /// índice único no admitiría guardarla de nuevo.
    /// </para>
    /// </summary>
    public class RecurringTransactionOccurrence : BaseEntity<int>, ITimestampedEntity
    {
        public RecurringTransaction RecurringTransaction { get; private set; } = default!;
        public int RecurringTransactionId { get; private set; }

        public DateOnly DueDate { get; private set; }

        /// <summary>
        /// Pendiente, Confirmada u Omitida. Programada no se guarda.
        /// </summary>
        public OccurrenceStatus Status { get; private set; }

        public Account Account { get; private set; } = default!;
        public int AccountId { get; private set; }

        public Category Category { get; private set; } = default!;
        public int CategoryId { get; private set; }

        public string Description { get; private set; } = default!;

        public decimal PlannedAmount { get; private set; }

        /// <summary>
        /// Transacción del pago o cobro. Solo en una Confirmada.
        /// </summary>
        public Transaction? Transaction { get; private set; }
        public int? TransactionId { get; private set; }

        /// <summary>
        /// Quién la confirmó. Solo en una Confirmada.
        /// </summary>
        public OccurrenceConfirmedBy? ConfirmedBy { get; private set; }

        public DateTime CreatedAt { get; private set; }

        public DateTime? LastModifiedAt { get; private set; }

        private RecurringTransactionOccurrence()
        {
            // PARA EF Core
        }

        /// <summary>
        /// Crea la ocurrencia como Pendiente con la copia de la plantilla de la regla.
        /// </summary>
        internal static RecurringTransactionOccurrence Pending(RecurringTransaction rule, DateOnly dueDate)
        {
            var occurrence = new RecurringTransactionOccurrence
            {
                RecurringTransactionId = rule.Id,
                DueDate = dueDate,
                Status = OccurrenceStatus.Pending,
                AccountId = rule.AccountId,
                CategoryId = rule.CategoryId,
                Description = rule.Description,
                PlannedAmount = rule.PlannedAmount,
            };

            // Una regla nueva todavía no tiene Id: se enlaza por la navegación y se guarda junto con
            // ella. Una existente se enlaza solo por Id, así no importa si el contexto la sigue.
            if (rule.Id == 0)
                occurrence.RecurringTransaction = rule;

            return occurrence;
        }

        /// <summary>
        /// La confirma a mano con la transacción del pago real. La copia de la plantilla no cambia.
        /// </summary>
        public void Confirm(Transaction transaction)
        {
            ArgumentNullException.ThrowIfNull(transaction);

            if (Status != OccurrenceStatus.Pending)
                throw new InvalidOperationException("Solo se puede confirmar una ocurrencia Pendiente.");

            Status = OccurrenceStatus.Confirmed;
            Transaction = transaction;
            ConfirmedBy = OccurrenceConfirmedBy.Manual;
        }

        public void SetCreated(DateTime? createdAt = null)
        {
            CreatedAt = createdAt ?? DateTime.UtcNow;
        }

        public void SetLastModified(DateTime? lastModifiedAt = null)
        {
            LastModifiedAt = lastModifiedAt ?? DateTime.UtcNow;
        }
    }
}
