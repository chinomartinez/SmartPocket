using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.Accounts.Usage;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Errors;
using SmartPocket.SharedKernel.Results;

namespace SmartPocket.Features.Accounts.Delete
{
    public class AccountDeleteCommandHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IAccountUsageQueryHandler _accountUsage;

        public AccountDeleteCommandHandler(ISmartPocketContext smartPocketContext, IAccountUsageQueryHandler accountUsage)
        {
            _smartPocketContext = smartPocketContext;
            _accountUsage = accountUsage;
        }

        /// <summary>
        /// Elimina una cuenta que no está en uso, junto con sus ajustes del sistema (saldo inicial y
        /// cambios de saldo), que solo afectan a esa cuenta. Una cuenta en uso no se puede eliminar.
        /// </summary>
        public async Task<SimpleResult<ErrorDetail>> SoftDelete(int id, CancellationToken cancellation)
        {
            var account = await _smartPocketContext.Query<Account>()
                .FirstOrDefaultAsync(a => a.Id == id, cancellation);

            if (account == null)
            {
                return new ErrorDetail($"Cuenta con ID {id} no encontrada.");
            }

            var usage = await _accountUsage.TryGet(id, cancellation);

            if (usage is { IsInUse: true })
            {
                return new ErrorDetail($"La cuenta \"{account.Name}\" está en uso y no se puede eliminar.");
            }

            var adjustments = await _smartPocketContext.Query<Transaction>()
                .Where(x => x.AccountId == id)
                .Where(x => x.TransactionSourceId == TransactionSourceType.SystemAdjustment)
                .ToListAsync(cancellation);

            _smartPocketContext.DeleteRange(adjustments);
            _smartPocketContext.DeleteEntity(account);

            await _smartPocketContext.SaveChangesAsync(cancellation);

            return SimpleResult<ErrorDetail>.Success();
        }
    }
}
