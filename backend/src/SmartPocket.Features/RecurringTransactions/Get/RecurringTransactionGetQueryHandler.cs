using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Persistence;

namespace SmartPocket.Features.RecurringTransactions.Get
{
    public class RecurringTransactionGetQueryHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly UserClock _userClock;

        public RecurringTransactionGetQueryHandler(
            ISmartPocketContext smartPocketContext,
            UserClock userClock)
        {
            _smartPocketContext = smartPocketContext;
            _userClock = userClock;
        }

        public async Task<List<RecurringTransactionGetDTO>> GetAll(CancellationToken cancellationToken)
        {
            var today = _userClock.Today();

            var rules = await _smartPocketContext.Query<RecurringTransaction>()
                .SelectTimelineRows()
                .ToListAsync(cancellationToken);

            // Las guardadas que cambian el resumen: las Pendientes (también las Vencidas), las que
            // ocupan una fecha desde hoy y, con "Después de N veces", todas, porque cuentan para el fin.
            var storedByRule = (await _smartPocketContext.Query<RecurringTransactionOccurrence>()
                    .Where(x => x.Status == OccurrenceStatus.Pending
                        || x.DueDate >= today
                        || x.RecurringTransaction.OccurrenceCount != null)
                    .Select(x => new { x.RecurringTransactionId, x.DueDate, x.Status })
                    .ToListAsync(cancellationToken))
                .ToLookup(
                    x => x.RecurringTransactionId,
                    x => new TimelineOccurrence(x.DueDate, x.Status));

            return rules
                .Select(rule => RecurringTransactionGetDTOMapper.ToRuleDTO<RecurringTransactionGetDTO>(
                    rule,
                    rule.Summarize(storedByRule[rule.Id], today)))
                // Las que no tienen próxima ocurrencia (Finalizadas, Canceladas y Activas con solo
                // Vencidas) van al final.
                .OrderBy(x => x.NextOccurrenceDate is null)
                .ThenBy(x => x.NextOccurrenceDate)
                .ThenBy(x => x.Description)
                .ToList();
        }
    }
}
