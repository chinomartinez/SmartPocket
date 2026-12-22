using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Persistence;

namespace SmartPocket.Features.Accounts.Usage
{
    public class AccountUsageQueryHandler : IAccountUsageQueryHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;

        public AccountUsageQueryHandler(ISmartPocketContext smartPocketContext)
        {
            _smartPocketContext = smartPocketContext;
        }

        public async Task<AccountUsageDTO?> TryGet(int accountId, CancellationToken cancellation)
        {
            var exists = await _smartPocketContext.Query<Account>()
                .AnyAsync(x => x.Id == accountId, cancellation);

            if (!exists) return null;

            return new AccountUsageDTO
            {
                TransactionCount = await _smartPocketContext.Query<Transaction>()
                    .Where(x => x.AccountId == accountId)
                    .Where(x => x.TransactionSourceId != TransactionSourceType.SystemAdjustment)
                    .CountAsync(cancellation),

                RecurringTransactionCount = await _smartPocketContext.Query<RecurringTransaction>()
                    .CountAsync(x => x.AccountId == accountId, cancellation),

                // Las de reglas que usan la cuenta ya cuentan con la regla.
                OccurrenceCount = await _smartPocketContext.Query<RecurringTransactionOccurrence>()
                    .Where(x => x.AccountId == accountId)
                    .Where(x => x.RecurringTransaction.AccountId != accountId)
                    .CountAsync(cancellation),
            };
        }
    }
}
