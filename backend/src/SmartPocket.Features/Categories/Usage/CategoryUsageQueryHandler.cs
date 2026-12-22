using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.CreditCards;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Domain.Transactions;
using SmartPocket.Persistence;

namespace SmartPocket.Features.Categories.Usage
{
    public class CategoryUsageQueryHandler : ICategoryUsageQueryHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;

        public CategoryUsageQueryHandler(ISmartPocketContext smartPocketContext)
        {
            _smartPocketContext = smartPocketContext;
        }

        public async Task<CategoryUsageDTO?> TryGet(int categoryId, CancellationToken cancellation)
        {
            var exists = await _smartPocketContext.Query<Category>()
                .AnyAsync(x => x.Id == categoryId, cancellation);

            if (!exists) return null;

            return new CategoryUsageDTO
            {
                TransactionCount = await _smartPocketContext.Query<Transaction>()
                    .CountAsync(x => x.CategoryId == categoryId, cancellation),

                RecurringTransactionCount = await _smartPocketContext.Query<RecurringTransaction>()
                    .CountAsync(x => x.CategoryId == categoryId, cancellation),

                // Las de reglas que usan la categoría ya cuentan con la regla.
                OccurrenceCount = await _smartPocketContext.Query<RecurringTransactionOccurrence>()
                    .Where(x => x.CategoryId == categoryId)
                    .Where(x => x.RecurringTransaction.CategoryId != categoryId)
                    .CountAsync(cancellation),

                CreditCardPurchaseCount = await _smartPocketContext.Query<CreditCardPurchase>()
                    .CountAsync(x => x.CategoryId == categoryId, cancellation),

                CreditCardSubscriptionCount = await _smartPocketContext.Query<CreditCardSubscription>()
                    .CountAsync(x => x.CategoryId == categoryId, cancellation),
            };
        }
    }
}
