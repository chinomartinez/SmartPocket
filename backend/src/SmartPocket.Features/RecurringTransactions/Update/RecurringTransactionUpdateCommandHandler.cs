using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Errors;

namespace SmartPocket.Features.RecurringTransactions.Update
{
    /// <summary>
    /// Editar la regla. Lo ya guardado no cambia: editar solo afecta a las Programadas (P1, H23, H24).
    /// </summary>
    public class RecurringTransactionUpdateCommandHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IValidator<RecurringTransactionUpdateCommand> _validator;
        private readonly DueOccurrenceProcessor _dueOccurrenceProcessor;
        private readonly UserClock _userClock;

        public RecurringTransactionUpdateCommandHandler(
            ISmartPocketContext smartPocketContext,
            IValidator<RecurringTransactionUpdateCommand> validator,
            DueOccurrenceProcessor dueOccurrenceProcessor,
            UserClock userClock)
        {
            _smartPocketContext = smartPocketContext;
            _validator = validator;
            _dueOccurrenceProcessor = dueOccurrenceProcessor;
            _userClock = userClock;
        }

        /// <summary>
        /// Pasos (C12): procesa hoy con los datos viejos, aplica el cambio, fija en hoy la fecha desde
        /// la que genera y procesa hoy con los datos nuevos. Todo en una transacción de base de datos.
        /// </summary>
        public async Task<ErrorDetailList> Update(
            RecurringTransactionUpdateCommand command,
            CancellationToken cancellationToken)
        {
            var validation = await _validator.ValidateCommand(command, cancellationToken);
            if (validation.IsNotValid) return validation.Errors;

            var today = _userClock.Today();

            await using var dbTransaction = await _smartPocketContext.BeginTransactionAsync(cancellationToken);

            var rule = await _smartPocketContext.Query<RecurringTransaction>()
                .FirstAsync(x => x.Id == command.Id, cancellationToken);

            var dateErrors = ValidateDatesAgainstRule(command, rule, today);
            if (!dateErrors.IsEmpty) return dateErrors;

            // Los vencimientos ya llegados que faltaban se guardan con los datos viejos.
            await _dueOccurrenceProcessor.AddDueOccurrences(rule, today, cancellationToken);
            await _smartPocketContext.SaveChangesAsync(cancellationToken);

            rule.Update(
                accountId: command.AccountId,
                categoryId: command.CategoryId,
                description: command.Description,
                plannedAmount: command.PlannedAmount,
                pattern: command.ToPattern(),
                generatesFrom: today,
                autoConfirm: command.AutoConfirm);

            // Si con los datos nuevos hoy es vencimiento, se guarda en el momento, igual que al crear.
            await _dueOccurrenceProcessor.AddDueOccurrences(rule, today, cancellationToken);
            await _smartPocketContext.SaveChangesAsync(cancellationToken);

            await dbTransaction.CommitAsync(cancellationToken);

            return ErrorDetailList.Empty;
        }

        /// <summary>
        /// Nunca se generan vencimientos pasados (H6): "Comienza el" y "Termina el" pueden quedar como
        /// estaban aunque sean pasados; si cambian, solo pueden ser hoy o una fecha posterior (C8,
        /// corregida en el ticket 11 para "Termina el"). Un fin que deja todo en el pasado no es un
        /// error: la regla queda Finalizada (H28).
        /// </summary>
        private static ErrorDetailList ValidateDatesAgainstRule(
            RecurringTransactionUpdateCommand command,
            RecurringTransaction rule,
            DateOnly today)
        {
            var errors = ErrorDetailList.Empty;

            if (command.StartDate < today && command.StartDate != rule.StartDate)
            {
                var label = RecurrencePatternValidator<RecurringTransactionUpdateCommand>.StartDateLabel(command);
                errors.Add(new ErrorDetail($"{label} solo puede quedar como estaba o ser hoy o una fecha posterior.")
                {
                    PropertyName = nameof(RecurringTransactionUpdateCommand.StartDate),
                });
            }

            var hasEndDate = command.Frequency != RecurrenceFrequency.Once && command.OccurrenceCount is null;

            if (hasEndDate && command.EndDate < today && command.EndDate != rule.EndDate)
            {
                errors.Add(new ErrorDetail("\"Termina el\" solo puede quedar como estaba o ser hoy o una fecha posterior.")
                {
                    PropertyName = nameof(RecurringTransactionUpdateCommand.EndDate),
                });
            }

            return errors;
        }
    }
}
