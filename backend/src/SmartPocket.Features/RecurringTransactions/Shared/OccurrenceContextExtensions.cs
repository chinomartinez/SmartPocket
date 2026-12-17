using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Persistence;

namespace SmartPocket.Features.RecurringTransactions.Shared
{
    /// <summary>
    /// Búsquedas que comparten las acciones sobre una ocurrencia (confirmar, omitir y deshacer),
    /// que la identifican por regla + vencimiento.
    /// </summary>
    public static class OccurrenceContextExtensions
    {
        /// <summary>
        /// La ocurrencia guardada de la regla en esa fecha; null si no hay.
        /// </summary>
        public static Task<RecurringTransactionOccurrence?> FindStoredOccurrence(
            this ISmartPocketContext context,
            int ruleId,
            DateOnly dueDate,
            CancellationToken cancellationToken)
        {
            return context.Query<RecurringTransactionOccurrence>()
                .FirstOrDefaultAsync(x => x.RecurringTransactionId == ruleId && x.DueDate == dueDate, cancellationToken);
        }

        /// <summary>
        /// La ocurrencia guardada de la regla en esa fecha o, si es una Programada, la guarda en ese
        /// momento con la copia de la plantilla (H20). Null si la fecha no es ni una ni otra.
        /// </summary>
        public static async Task<RecurringTransactionOccurrence?> FindOrStoreScheduledOccurrence(
            this ISmartPocketContext context,
            int ruleId,
            DateOnly dueDate,
            DateOnly today,
            CancellationToken cancellationToken)
        {
            var occurrence = await context.FindStoredOccurrence(ruleId, dueDate, cancellationToken);
            if (occurrence is not null) return occurrence;

            var rule = await context.Query<RecurringTransaction>()
                .FirstAsync(x => x.Id == ruleId, cancellationToken);

            if (!rule.IsScheduled(dueDate, today)) return null;

            occurrence = rule.CreateScheduledOccurrence(dueDate, today);
            context.AddEntity(occurrence);

            return occurrence;
        }

        /// <summary>
        /// Elimina (soft delete) el pago que soltó una ocurrencia, si había uno.
        /// </summary>
        public static async Task DeleteReleasedTransaction(
            this ISmartPocketContext context,
            int? transactionId,
            CancellationToken cancellationToken)
        {
            if (transactionId is null) return;

            var transaction = await context.Query<Transaction>()
                .FirstOrDefaultAsync(x => x.Id == transactionId, cancellationToken);

            if (transaction is not null)
                context.DeleteEntity(transaction);
        }
    }
}
