using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Persistence;

namespace SmartPocket.Features.RecurringTransactions.Shared
{
    /// <summary>
    /// Procesar vencimientos (ADR-0004, ADR-0005): guarda los vencimientos que ya llegaron y todavía
    /// no están guardados, como Pendientes o, con confirmación automática, Confirmada la de hoy y
    /// Pendientes con la marca las procesadas tarde. Nunca modifica una ocurrencia guardada; es idempotente.
    /// Lo usan el job, la puesta al día al arrancar y los handlers de la regla.
    /// </summary>
    public class DueOccurrenceProcessor : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;

        public DueOccurrenceProcessor(ISmartPocketContext smartPocketContext)
        {
            _smartPocketContext = smartPocketContext;
        }

        /// <summary>
        /// Agrega al contexto, sin guardar, las ocurrencias que le faltan a la regla hasta hoy.
        /// </summary>
        public async Task AddDueOccurrences(
            RecurringTransaction rule,
            DateOnly today,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(rule);

            // Todas las fechas guardadas: con "Después de N veces" también cuentan las anteriores a
            // la fecha desde la que genera, para el fin (ticket 11).
            var storedDueDates = rule.Id == 0
                ? []
                : await _smartPocketContext.Query<RecurringTransactionOccurrence>()
                    .Where(x => x.RecurringTransactionId == rule.Id)
                    .Select(x => x.DueDate)
                    .ToHashSetAsync(cancellationToken);

            // La transacción de la confirmación automática lleva el tipo de la categoría; sin
            // confirmación automática no hace falta. Se lee aunque la categoría esté eliminada, para
            // no registrar un ingreso como gasto.
            var isIncome = rule.AutoConfirm
                && await _smartPocketContext.Query<Category>()
                    .IgnoreQueryFilters()
                    .Where(x => x.Id == rule.CategoryId)
                    .Select(x => x.IsIncome)
                    .FirstAsync(cancellationToken);

            _smartPocketContext.AddRange(rule.CreateDueOccurrences(storedDueDates, today, isIncome));
        }

        /// <summary>
        /// Procesa todas las reglas no eliminadas hasta hoy. Si el servidor estuvo caído, crea
        /// las que faltan sin duplicar. Guarda regla por regla: si una falla (por ejemplo, porque
        /// otro proceso guardó la misma fecha a la vez), se descarta y se sigue con las demás.
        /// </summary>
        /// <returns>Las reglas que no se pudieron procesar; la próxima corrida las retoma.</returns>
        public async Task<IReadOnlyList<int>> ProcessAll(DateOnly today, CancellationToken cancellationToken)
        {
            var rules = await _smartPocketContext.Query<RecurringTransaction>()
                .Where(x => x.GeneratesFrom <= today)
                .ToListAsync(cancellationToken);

            var failedRuleIds = new List<int>();

            foreach (var rule in rules)
            {
                try
                {
                    await AddDueOccurrences(rule, today, cancellationToken);
                    await _smartPocketContext.SaveChangesAsync(cancellationToken);
                }
                catch (DbUpdateException)
                {
                    // Lo que quedó sin guardar no debe arrastrarse al guardado de la regla siguiente.
                    _smartPocketContext.DiscardAllChanges();
                    failedRuleIds.Add(rule.Id);
                }
            }

            return failedRuleIds;
        }
    }
}
