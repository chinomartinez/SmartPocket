using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Persistence;

namespace SmartPocket.Features.Transactions.GetById
{
    public class ManualTransactionGetByIdQueryHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;

        public ManualTransactionGetByIdQueryHandler(ISmartPocketContext smartPocketContext)
        {
            _smartPocketContext = smartPocketContext;
        }

        /// <summary>
        /// Devuelve null si no existe o no es manual: las demás se editan en la página dueña de su origen.
        /// </summary>
        public async Task<ManualTransactionGetByIdDTO?> GetById(int id, CancellationToken cancellationToken)
        {
            var result = await _smartPocketContext.Query<Transaction>()
                .Where(x => x.Id == id && x.TransactionSourceId == TransactionSourceType.ManualEntry)
                .Select(x => new ManualTransactionGetByIdDTO
                {
                    Id = x.Id,
                    AccountId = x.AccountId,
                    AccountMoney = new MoneyDTO
                    {
                        Amount = x.Amount,
                        CurrencyCode = x.Account.CurrencyCode
                    },
                    CategoryId = x.CategoryId.GetValueOrDefault(),
                    EffectiveDate = x.EffectiveDate,
                    Description = x.Description,
                    IsIncome = x.IsIncome
                })
                .FirstOrDefaultAsync(cancellationToken);

            return result;
        }
    }
}
