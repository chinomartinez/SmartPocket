using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.Currencies;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Features.Shared.Icons;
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
                .Select(x => new
                {
                    x.Id,
                    x.Description,
                    x.Category.IsIncome,
                    x.PlannedAmount,
                    x.Frequency,
                    x.Interval,
                    x.DaysOfWeek,
                    x.DaysOfMonth,
                    x.StartDate,
                    x.EndDate,
                    x.OccurrenceCount,
                    Account = new
                    {
                        x.AccountId,
                        x.Account.Name,
                        x.Account.CurrencyCode,
                        Icon = new
                        {
                            x.Account.Icon.Code,
                            x.Account.Icon.ColorHex,
                        },
                    },
                    Category = new
                    {
                        x.CategoryId,
                        x.Category.Name,
                        Icon = new
                        {
                            x.Category.Icon.Code,
                            x.Category.Icon.ColorHex,
                        },
                    },
                })
                .ToListAsync(cancellationToken);

            // Las guardadas que cambian el resumen: las Pendientes (también las Vencidas) y las que
            // ocupan una fecha desde hoy. Las resueltas anteriores a hoy no cambian nada.
            var storedByRule = (await _smartPocketContext.Query<RecurringTransactionOccurrence>()
                    .Where(x => x.Status == OccurrenceStatus.Pending || x.DueDate >= today)
                    .Select(x => new { x.RecurringTransactionId, x.DueDate, x.Status })
                    .ToListAsync(cancellationToken))
                .ToLookup(
                    x => x.RecurringTransactionId,
                    x => new TimelineOccurrence(x.DueDate, x.Status));

            return rules
                .Select(x =>
                {
                    var pattern = new RecurrencePattern(
                        x.Frequency,
                        x.StartDate,
                        x.Interval,
                        x.DaysOfWeek,
                        x.DaysOfMonth,
                        x.EndDate,
                        x.OccurrenceCount);

                    var summary = RecurrenceTimeline.Summarize(pattern, storedByRule[x.Id], today);

                    return new RecurringTransactionGetDTO
                    {
                        Id = x.Id,
                        Description = x.Description,
                        IsIncome = x.IsIncome,
                        PlannedAmount = x.PlannedAmount,
                        Frequency = x.Frequency,
                        Interval = x.Interval,
                        DaysOfWeek = x.DaysOfWeek,
                        DaysOfMonth = x.DaysOfMonth,
                        StartDate = x.StartDate,
                        EndDate = x.EndDate,
                        OccurrenceCount = x.OccurrenceCount,
                        Status = summary.Status,
                        NextOccurrenceDate = summary.NextOccurrenceDate,
                        OverdueCount = summary.OverdueCount,
                        Currency = CurrencyItemDTOMapper.GetByCode(x.Account.CurrencyCode),
                        Account = new()
                        {
                            Id = x.Account.AccountId,
                            Name = x.Account.Name,
                            Icon = new IconDTO
                            {
                                Code = x.Account.Icon.Code,
                                ColorHex = x.Account.Icon.ColorHex,
                            },
                        },
                        Category = new()
                        {
                            Id = x.Category.CategoryId,
                            Name = x.Category.Name,
                            Icon = new IconDTO
                            {
                                Code = x.Category.Icon.Code,
                                ColorHex = x.Category.Icon.ColorHex,
                            },
                        },
                    };
                })
                // Las Finalizadas (sin próxima ocurrencia) van al final.
                .OrderBy(x => x.NextOccurrenceDate is null)
                .ThenBy(x => x.NextOccurrenceDate)
                .ThenBy(x => x.Description)
                .ToList();
        }
    }
}
