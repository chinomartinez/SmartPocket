using SmartPocket.Domain.Transactions;
using SmartPocket.Domain.Transfers;
using SmartPocket.Features.Transactions.Shared;
using SmartPocket.Persistence;

namespace SmartPocket.Features.Reports.Shared
{
    /// <summary>
    /// Qué transacciones cuentan en Reportes. Toda consulta de Reportes parte de acá, para que sus
    /// montos coincidan.
    /// </summary>
    public static class ReportTransactions
    {
        /// <summary>
        /// Las transacciones de las cuentas elegidas que cuentan: las mismas que muestran Transacciones y
        /// el dashboard (<see cref="TransactionRows.IsShown"/>), menos las dos de una transferencia entre
        /// cuentas elegidas, porque esa plata no salió de lo que se está mirando. Si la otra cuenta no
        /// está elegida, la transferencia cuenta como gasto o como ingreso, según el lado.
        /// </summary>
        public static IQueryable<Transaction> QueryCounted(
            ISmartPocketContext context,
            List<int> accountIds)
        {
            return context.Query<Transaction>()
                .Where(x => accountIds.Contains(x.AccountId))
                .Where(TransactionRows.IsShown)
                .Where(x => !context.Query<Transfer>().Any(transfer =>
                    (transfer.OriginTransactionId == x.Id || transfer.DestinationTransactionId == x.Id)
                    && accountIds.Contains(transfer.OriginTransaction.AccountId)
                    && accountIds.Contains(transfer.DestinationTransaction.AccountId)));
        }

        /// <summary>
        /// Las del mes o del año al que pertenece <paramref name="date"/>, por su fecha efectiva.
        /// </summary>
        public static IQueryable<Transaction> InPeriod(
            this IQueryable<Transaction> transactions,
            ReportGrouping grouping,
            DateOnly date)
        {
            var periodStart = grouping.PeriodStartOf(date);
            var nextPeriodStart = grouping.NextPeriodStart(periodStart);

            return transactions.Where(x => x.EffectiveDate >= periodStart && x.EffectiveDate < nextPeriodStart);
        }
    }
}
