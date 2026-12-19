using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Persistence;

namespace SmartPocket.Features.RecurringTransactions.Shared
{
    /// <summary>
    /// Búsquedas que comparten las acciones sobre una ocurrencia (confirmar, omitir, deshacer y
    /// editar la transacción),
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

            var stored = await context.GetStoredTimeline(ruleId, cancellationToken);

            if (!rule.IsScheduled(dueDate, stored, today)) return null;

            occurrence = rule.CreateScheduledOccurrence(dueDate, stored, today);
            context.AddEntity(occurrence);

            return occurrence;
        }

        /// <summary>
        /// Todas las ocurrencias guardadas de la regla, para su línea de tiempo.
        /// </summary>
        public static async Task<List<TimelineOccurrence>> GetStoredTimeline(
            this ISmartPocketContext context,
            int ruleId,
            CancellationToken cancellationToken)
        {
            var stored = await context.Query<RecurringTransactionOccurrence>()
                .Where(x => x.RecurringTransactionId == ruleId)
                .Select(x => new { x.DueDate, x.Status })
                .ToListAsync(cancellationToken);

            return stored.Select(x => new TimelineOccurrence(x.DueDate, x.Status)).ToList();
        }

        /// <summary>
        /// El tipo (ingreso o gasto) de la categoría elegida para el pago, y si es del mismo tipo que
        /// la de la copia (H26). Si la categoría de la copia fue eliminada, no se controla el tipo
        /// (ticket 14). La categoría elegida ya se validó que exista.
        /// </summary>
        public static async Task<(bool IsIncome, bool MatchesCopy)> GetPaymentCategoryType(
            this ISmartPocketContext context,
            int copyCategoryId,
            int categoryId,
            CancellationToken cancellationToken)
        {
            var categoryTypes = await context.Query<Category>()
                .Where(x => x.Id == categoryId || x.Id == copyCategoryId)
                .ToDictionaryAsync(x => x.Id, x => x.IsIncome, cancellationToken);

            var isIncome = categoryTypes[categoryId];
            var matchesCopy = !categoryTypes.TryGetValue(copyCategoryId, out var copyIsIncome) || copyIsIncome == isIncome;

            return (isIncome, matchesCopy);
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
