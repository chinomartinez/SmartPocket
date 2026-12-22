using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.Categories.Usage;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Errors;

namespace SmartPocket.Features.Categories.Update
{
    public class CategoryUpdateCommandHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IValidator<CategoryUpdateCommand> _validator;
        private readonly ICategoryUsageQueryHandler _categoryUsage;

        public CategoryUpdateCommandHandler(ISmartPocketContext smartPocketContext,
            IValidator<CategoryUpdateCommand> validator,
            ICategoryUsageQueryHandler categoryUsage)
        {
            _smartPocketContext = smartPocketContext;
            _validator = validator;
            _categoryUsage = categoryUsage;
        }

        /// <summary>
        /// Edita una categoría. Las del sistema no se editan, y el tipo (ingreso o gasto) se cambia
        /// solo si la categoría no está en uso: si no, lo que la usa quedaría con el signo contrario.
        /// </summary>
        public async Task<ErrorDetailList> Update(CategoryUpdateCommand request, CancellationToken cancellationToken)
        {
            var validation = await _validator.ValidateCommand(request, cancellationToken);
            if (validation.IsNotValid) return validation.Errors;

            var entity = await _smartPocketContext.Query<Category>()
                .Where(x => x.Id == request.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (entity == null)
            {
                return new ErrorDetailList($"Categoria con ID {request.Id} no encontrada.");
            }

            if (entity.IsDefault)
            {
                return new ErrorDetailList($"La categoría \"{entity.Name}\" es del sistema y no se puede editar.");
            }

            if (entity.IsIncome != request.IsIncome)
            {
                var usage = await _categoryUsage.TryGet(entity.Id, cancellationToken);

                if (usage is { IsInUse: true })
                {
                    return new ErrorDetailList(new ErrorDetail($"La categoría \"{entity.Name}\" está en uso y no se le puede cambiar el tipo.")
                    {
                        PropertyName = nameof(CategoryUpdateCommand.IsIncome),
                    });
                }
            }

            entity.Update(
                name: request.Name,
                icon: request.Icon.ToDomainIcon(),
                isIncome: request.IsIncome);

            await _smartPocketContext.SaveChangesAsync(cancellationToken);

            return ErrorDetailList.Empty;
        }
    }
}
