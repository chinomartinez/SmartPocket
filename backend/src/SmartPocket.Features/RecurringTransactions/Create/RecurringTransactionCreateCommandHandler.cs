using FluentValidation;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Results;

namespace SmartPocket.Features.RecurringTransactions.Create
{
    public class RecurringTransactionCreateCommandHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IValidator<RecurringTransactionCreateCommand> _validator;

        public RecurringTransactionCreateCommandHandler(
            ISmartPocketContext smartPocketContext,
            IValidator<RecurringTransactionCreateCommand> validator)
        {
            _smartPocketContext = smartPocketContext;
            _validator = validator;
        }

        public async Task<ResultWithErrors<RecurringTransactionCreateResponse>> Create(
            RecurringTransactionCreateCommand command,
            CancellationToken cancellationToken)
        {
            var validation = await _validator.ValidateCommand(command, cancellationToken);
            if (validation.IsNotValid) return validation.Errors;

            var recurringTransaction = new RecurringTransaction(
                accountId: command.AccountId,
                categoryId: command.CategoryId,
                isIncome: command.IsIncome,
                description: command.Description,
                plannedAmount: command.PlannedAmount,
                pattern: command.ToPattern());

            _smartPocketContext.AddEntity(recurringTransaction);

            await _smartPocketContext.SaveChangesAsync(cancellationToken);

            return new RecurringTransactionCreateResponse(recurringTransaction.Id);
        }
    }
}
