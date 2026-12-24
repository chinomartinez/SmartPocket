using FluentValidation;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Results;

namespace SmartPocket.Features.Transactions.Create
{
    public class ManualTransactionCreateCommandHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IValidator<ManualTransactionCreateCommand> _validator;

        public ManualTransactionCreateCommandHandler(ISmartPocketContext smartPocketContext,
            IValidator<ManualTransactionCreateCommand> validator)
        {
            _smartPocketContext = smartPocketContext;
            _validator = validator;
        }

        public async Task<ResultWithErrors<int>> Create(ManualTransactionCreateCommand request, CancellationToken cancellationToken)
        {
            var validations = await _validator.ValidateCommand(request, cancellationToken);
            if (validations.IsNotValid) return validations.Errors;

            var entity = Transaction.CreateAsManualEntry(
                accountId: request.AccountId,
                categoryId: request.CategoryId,
                amount: request.Amount,
                effectiveDate: request.EffectiveDate,
                isIncome: request.IsIncome,
                description: request.Description);

            _smartPocketContext.AddEntity(entity);

            await _smartPocketContext.SaveChangesAsync(cancellationToken);

            return entity.Id;
        }
    }
}
