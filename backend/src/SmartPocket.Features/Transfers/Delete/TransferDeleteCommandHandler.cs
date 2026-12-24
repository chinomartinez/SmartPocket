using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Transfers;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Errors;
using SmartPocket.SharedKernel.Results;

namespace SmartPocket.Features.Transfers.Delete
{
    public class TransferDeleteCommandHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;

        public TransferDeleteCommandHandler(ISmartPocketContext smartPocketContext)
        {
            _smartPocketContext = smartPocketContext;
        }

        public async Task<SimpleResult<ErrorDetail>> Delete(int id, CancellationToken cancellation)
        {
            var transfer = await _smartPocketContext.Query<Transfer>()
                .Include(t => t.OriginTransaction)
                .Include(t => t.DestinationTransaction)
                .Where(t => t.Id == id)
                .FirstOrDefaultAsync(cancellation);

            if (transfer is null)
            {
                return new ErrorDetail($"Transferencia con ID {id} no encontrada.");
            }

            _smartPocketContext.DeleteEntity(transfer);
            _smartPocketContext.DeleteEntity(transfer.OriginTransaction);
            _smartPocketContext.DeleteEntity(transfer.DestinationTransaction);

            await _smartPocketContext.SaveChangesAsync(cancellation);

            return SimpleResult<ErrorDetail>.Success();
        }
    }
}
