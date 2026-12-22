using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.Categories.Usage;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Errors;
using SmartPocket.SharedKernel.Results;

namespace SmartPocket.Features.Categories.Remove
{
    public class CategoryRemoveCommandHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly ICategoryUsageQueryHandler _categoryUsage;

        public CategoryRemoveCommandHandler(ISmartPocketContext smartPocketContext, ICategoryUsageQueryHandler categoryUsage)
        {
            _smartPocketContext = smartPocketContext;
            _categoryUsage = categoryUsage;
        }

        /// <summary>
        /// Elimina una categoría que no está en uso. Las categorías del sistema no se eliminan.
        /// </summary>
        public async Task<SimpleResult<ErrorDetail>> Remove(int id, CancellationToken cancellationToken)
        {
            var entity = await _smartPocketContext.Query<Category>()
                .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

            if (entity is null) 
                return new ErrorDetail($"No existe categoria con Id '{id}'.");

            if (entity.IsDefault)
                return new ErrorDetail($"La categoría \"{entity.Name}\" es del sistema y no se puede eliminar.");

            var usage = await _categoryUsage.TryGet(id, cancellationToken);

            if (usage is { IsInUse: true })
                return new ErrorDetail($"La categoría \"{entity.Name}\" está en uso y no se puede eliminar.");

            _smartPocketContext.DeleteEntity(entity);

            await _smartPocketContext.SaveChangesAsync(cancellationToken);

            return SimpleResult<ErrorDetail>.Success();
        }
    }
}
