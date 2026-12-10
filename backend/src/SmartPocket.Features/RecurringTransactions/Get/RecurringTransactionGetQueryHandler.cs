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
                    x.IsIncome,
                    x.PlannedAmount,
                    x.Frequency,
                    x.Interval,
                    x.DaysOfWeek,
                    x.DaysOfMonth,
                    x.FirstDueDate,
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

            return rules
                .Select(x => new RecurringTransactionGetDTO
                {
                    Id = x.Id,
                    Description = x.Description,
                    IsIncome = x.IsIncome,
                    PlannedAmount = x.PlannedAmount,
                    Frequency = x.Frequency,
                    Interval = x.Interval,
                    DaysOfWeek = x.DaysOfWeek,
                    DaysOfMonth = x.DaysOfMonth,
                    FirstDueDate = x.FirstDueDate,
                    EndDate = x.EndDate,
                    OccurrenceCount = x.OccurrenceCount,
                    NextDueDate = RecurrenceCalendar.NextDueDate(
                        new RecurrencePattern(
                            x.Frequency,
                            x.FirstDueDate,
                            x.Interval,
                            x.DaysOfWeek,
                            x.DaysOfMonth,
                            x.EndDate,
                            x.OccurrenceCount),
                        today),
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
                })
                // Las reglas sin próximo vencimiento van al final.
                .OrderBy(x => x.NextDueDate is null)
                .ThenBy(x => x.NextDueDate)
                .ThenBy(x => x.Description)
                .ToList();
        }
    }
}
