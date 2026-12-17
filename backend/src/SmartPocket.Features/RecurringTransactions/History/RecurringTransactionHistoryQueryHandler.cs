using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Results;

namespace SmartPocket.Features.RecurringTransactions.History
{
    /// <summary>
    /// Historial de una regla: lo resuelto (Confirmadas y Omitidas) con fecha anterior a hoy, dentro
    /// del período, del más nuevo al más viejo. Lo de hoy en adelante va en las próximas fechas del
    /// detalle (C11) y las Vencidas, en su propio bloque.
    /// </summary>
    public class RecurringTransactionHistoryQueryHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IValidator<RecurringTransactionHistoryQuery> _validator;
        private readonly UserClock _userClock;

        public RecurringTransactionHistoryQueryHandler(
            ISmartPocketContext smartPocketContext,
            IValidator<RecurringTransactionHistoryQuery> validator,
            UserClock userClock)
        {
            _smartPocketContext = smartPocketContext;
            _validator = validator;
            _userClock = userClock;
        }

        public async Task<ResultWithErrors<List<OccurrenceItemDTO>>> GetHistory(
            RecurringTransactionHistoryQuery query,
            CancellationToken cancellationToken)
        {
            var validation = await _validator.ValidateCommand(query, cancellationToken);
            if (validation.IsNotValid) return validation.Errors;

            var today = _userClock.Today();

            var rule = await _smartPocketContext.Query<RecurringTransaction>()
                .Where(x => x.Id == query.RecurringTransactionId)
                .SelectTimelineRows()
                .FirstAsync(cancellationToken);

            var stored = await _smartPocketContext.Query<RecurringTransactionOccurrence>()
                .Where(x => x.RecurringTransactionId == query.RecurringTransactionId
                    && (x.Status == OccurrenceStatus.Confirmed || x.Status == OccurrenceStatus.Skipped)
                    && x.DueDate < today
                    && x.DueDate >= query.From
                    && x.DueDate <= query.To)
                .OrderByDescending(x => x.DueDate)
                .SelectStoredRows()
                .ToListAsync(cancellationToken);

            return stored
                .Select(x => OccurrenceRows.ToItem(rule, x.ToTimelineOccurrence(), x, today))
                .ToList();
        }
    }
}
