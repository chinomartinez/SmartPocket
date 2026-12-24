using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Errors;

namespace SmartPocket.Features.Transactions.Update
{
    public class ManualTransactionUpdateCommandHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IValidator<ManualTransactionUpdateCommand> _validator;

        public ManualTransactionUpdateCommandHandler(ISmartPocketContext smartPocketContext,
            IValidator<ManualTransactionUpdateCommand> validator)
        {
            _smartPocketContext = smartPocketContext;
            _validator = validator;
        }

        public async Task<ErrorDetailList> Update(ManualTransactionUpdateCommand request, CancellationToken cancellationToken)
        {
            var validations = await _validator.ValidateCommand(request, cancellationToken);
            if (validations.IsNotValid) return validations.Errors;

            var entity = await _smartPocketContext.Query<Transaction>()
                .Where(t => t.Id == request.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (entity == null)
            {
                return new ErrorDetailList($"Transacción con ID {request.Id} no encontrada.");
            }

            if (entity.TransactionSourceId != TransactionSourceType.ManualEntry)
            {
                return new ErrorDetailList($"La transacción con ID {request.Id} no puede ser editada porque no es de tipo 'ManualEntry'.");
            }

            entity.Update(
                accountId: request.AccountId,
                categoryId: request.CategoryId,
                amount: request.Amount,
                effectiveDate: request.EffectiveDate,
                isIncome: request.IsIncome,
                description: request.Description);

            await _smartPocketContext.SaveChangesAsync(cancellationToken);

            return ErrorDetailList.Empty;
        }
    }
}
