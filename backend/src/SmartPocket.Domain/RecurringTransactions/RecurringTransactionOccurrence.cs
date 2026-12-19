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

        /// <summary>
        /// Marca "No se pudo confirmar automáticamente" (H21): la regla tiene confirmación automática
        /// y el vencimiento se procesó tarde, así que quedó Pendiente para que la resuelva el usuario.
        /// Se quita al resolverla a mano (confirmar u omitir); deshacer no la agrega ni la quita (C13).
        /// </summary>
        public bool AutoConfirmFailed { get; private set; }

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
        /// Crea la ocurrencia de hoy de una regla con confirmación automática, ya Confirmada
        /// (automática), con la transacción del monto planificado, la fecha de pago igual al
        /// vencimiento y la cuenta, categoría y descripción de la copia (H19).
        /// </summary>
        internal static RecurringTransactionOccurrence ConfirmedAutomatically(
            RecurringTransaction rule,
            DateOnly dueDate,
            bool isIncome)
        {
            var occurrence = Pending(rule, dueDate);

            occurrence.Status = OccurrenceStatus.Confirmed;
            occurrence.ConfirmedBy = OccurrenceConfirmedBy.Automatic;
            occurrence.Transaction = Transaction.CreateAsRecurringTransaction(
                accountId: occurrence.AccountId,
                categoryId: occurrence.CategoryId,
                amount: occurrence.PlannedAmount,
                effectiveDate: dueDate,
                isIncome: isIncome,
                description: occurrence.Description);

            return occurrence;
        }

        /// <summary>
        /// Crea como Pendiente, con la marca, la ocurrencia de una regla con confirmación automática
        /// que se procesó tarde (H21).
        /// </summary>
        internal static RecurringTransactionOccurrence PendingAutoConfirmFailed(RecurringTransaction rule, DateOnly dueDate)
        {
            var occurrence = Pending(rule, dueDate);
            occurrence.AutoConfirmFailed = true;

            return occurrence;
        }

        /// <summary>
        /// La confirma a mano con la transacción del pago real, desde Pendiente u Omitida (C5).
        /// La copia de la plantilla no cambia. Quita la marca: ya la resolvió el usuario.
        /// </summary>
        public void Confirm(Transaction transaction)
        {
            ArgumentNullException.ThrowIfNull(transaction);

            if (Status is not (OccurrenceStatus.Pending or OccurrenceStatus.Skipped))
                throw new InvalidOperationException("Solo se puede confirmar una ocurrencia Pendiente u Omitida.");

            Status = OccurrenceStatus.Confirmed;
            Transaction = transaction;
            ConfirmedBy = OccurrenceConfirmedBy.Manual;
            AutoConfirmFailed = false;
        }

        /// <summary>
        /// Corrige la transacción de una Confirmada con los datos del pago real. La copia de la
        /// plantilla y el vencimiento no cambian (H25). Pasa a confirmada a mano, aunque se haya
        /// confirmado sola: el usuario ya la revisó (decisión del usuario, ticket 08).
        /// Necesita la transacción cargada.
        /// </summary>
        public void UpdateTransaction(
            int accountId,
            int categoryId,
            decimal amount,
            DateOnly paymentDate,
            bool isIncome,
            string description)
        {
            if (Status != OccurrenceStatus.Confirmed || Transaction is null)
                throw new InvalidOperationException("Solo se puede editar la transacción de una ocurrencia Confirmada.");

            Transaction.Update(
                accountId: accountId,
                amount: amount,
                effectiveDate: paymentDate,
                isIncome: isIncome,
                description: description,
                categoryId: categoryId);

            ConfirmedBy = OccurrenceConfirmedBy.Manual;
        }

        /// <summary>
        /// La omite: no se pagó ni se cobró. Sin motivo (C6). La copia de la plantilla no cambia.
        /// Quita la marca: ya la resolvió el usuario.
        /// Una Confirmada suelta su transacción: devuelve su id para que quien llama la elimine (C5).
        /// </summary>
        public int? Skip()
        {
            if (Status is not (OccurrenceStatus.Pending or OccurrenceStatus.Confirmed))
                throw new InvalidOperationException("Solo se puede omitir una ocurrencia Pendiente o Confirmada.");

            Status = OccurrenceStatus.Skipped;
            AutoConfirmFailed = false;
            return ReleaseTransaction();
        }

        /// <summary>
        /// Deshace una Confirmada u Omitida: vuelve a Pendiente, con la misma copia de la plantilla.
        /// Una Confirmada suelta su transacción: devuelve su id para que quien llama la elimine.
        /// </summary>
        public int? Undo()
        {
            if (Status is not (OccurrenceStatus.Confirmed or OccurrenceStatus.Skipped))
                throw new InvalidOperationException("Solo se puede deshacer una ocurrencia Confirmada u Omitida.");

            Status = OccurrenceStatus.Pending;
            return ReleaseTransaction();
        }

        private int? ReleaseTransaction()
        {
            var transactionId = TransactionId;

            Transaction = null;
            TransactionId = null;
            ConfirmedBy = null;

            return transactionId;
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
