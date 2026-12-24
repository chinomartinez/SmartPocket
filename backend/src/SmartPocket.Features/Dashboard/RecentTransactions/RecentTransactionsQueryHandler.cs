using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.Transactions.Shared;
using SmartPocket.Persistence;

namespace SmartPocket.Features.Dashboard.RecentTransactions
{
    public class RecentTransactionsQueryHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;

        public RecentTransactionsQueryHandler(ISmartPocketContext smartPocketContext)
        {
            _smartPocketContext = smartPocketContext;
        }

        public async Task<List<TransactionRowDTO>> Get(RecentTransactionsRequest request,
            CancellationToken cancellation)
        {
            var transactions = await _smartPocketContext.Query<Transaction>()
                .Where(TransactionRows.IsShown)
                .Where(x => request.AccountId == 0 || x.AccountId == request.AccountId)
                .OrderByDescending(t => t.EffectiveDate)
                .ThenByDescending(x => x.CreatedAt)
                .SelectRows(_smartPocketContext)
                .Take(request.Count)
                .ToListAsync(cancellation);

            return transactions;
        }
    }
}
