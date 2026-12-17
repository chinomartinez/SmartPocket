using FluentValidation;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Results;

namespace SmartPocket.Features.RecurringTransactions.Create
{
    public class RecurringTransactionCreateCommandHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IValidator<RecurringTransactionCreateCommand> _validator;
        private readonly DueOccurrenceProcessor _dueOccurrenceProcessor;
        private readonly UserClock _userClock;

        public RecurringTransactionCreateCommandHandler(
            ISmartPocketContext smartPocketContext,
            IValidator<RecurringTransactionCreateCommand> validator,
            DueOccurrenceProcessor dueOccurrenceProcessor,
            UserClock userClock)
        {
            _smartPocketContext = smartPocketContext;
            _validator = validator;
            _dueOccurrenceProcessor = dueOccurrenceProcessor;
            _userClock = userClock;
        }

        public async Task<ResultWithErrors<RecurringTransactionCreateResponse>> Create(
            RecurringTransactionCreateCommand command,
            CancellationToken cancellationToken)
        {
            var validation = await _validator.ValidateCommand(command, cancellationToken);
            if (validation.IsNotValid) return validation.Errors;

            var today = _userClock.Today();

            var recurringTransaction = new RecurringTransaction(
                accountId: command.AccountId,
                categoryId: command.CategoryId,
                description: command.Description,
                plannedAmount: command.PlannedAmount,
                pattern: command.ToPattern(),
                generatesFrom: today,
                autoConfirm: command.AutoConfirm);

            _smartPocketContext.AddEntity(recurringTransaction);

            // Si la regla vence hoy, el vencimiento se guarda en el momento (H18), en el mismo
            // guardado que la regla: Pendiente, o Confirmada si tiene confirmación automática.
            await _dueOccurrenceProcessor.AddDueOccurrences(recurringTransaction, today, cancellationToken);

            await _smartPocketContext.SaveChangesAsync(cancellationToken);

            return new RecurringTransactionCreateResponse(recurringTransaction.Id);
        }
    }
}
