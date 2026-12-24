using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.Transactions.Shared;
using SmartPocket.Persistence;

namespace SmartPocket.Features.Transactions.List
{
    public class TransactionListQueryHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;

        public TransactionListQueryHandler(ISmartPocketContext smartPocketContext)
        {
            _smartPocketContext = smartPocketContext;
        }

        public async Task<List<TransactionRowDTO>> Get(TransactionListRequest request,
            CancellationToken cancellation)
        {
            var query = _smartPocketContext.Query<Transaction>()
                .Where(TransactionRows.IsShown)
                .Where(x => x.AccountId == request.AccountId)
                .Where(x => x.IsIncome == request.IsIncome)
                .Where(x => x.EffectiveDate >= request.From && x.EffectiveDate <= request.To);

            if (!string.IsNullOrEmpty(request.Search))
            {
                query = query.Where(x => x.Description != null && x.Description.Contains(request.Search));
            }

            var result = await query
                .OrderByDescending(x => x.EffectiveDate)
                .ThenByDescending(x => x.CreatedAt)
                .SelectRows(_smartPocketContext)
                .ToListAsync(cancellation);

            return result;
        }
    }
}
