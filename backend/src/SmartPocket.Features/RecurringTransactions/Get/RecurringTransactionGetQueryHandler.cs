using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.Currencies;
using SmartPocket.Features.Shared.Icons;
using SmartPocket.Persistence;

namespace SmartPocket.Features.RecurringTransactions.Get
{
    public class RecurringTransactionGetQueryHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly TimeProvider _timeProvider;

        public RecurringTransactionGetQueryHandler(
            ISmartPocketContext smartPocketContext,
            TimeProvider timeProvider)
        {
            _smartPocketContext = smartPocketContext;
            _timeProvider = timeProvider;
        }

        public async Task<List<RecurringTransactionGetDTO>> GetAll(CancellationToken cancellationToken)
        {
            var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

            var rules = await _smartPocketContext.Query<RecurringTransaction>()
                .Select(x => new
                {
                    x.Id,
                    x.Description,
                    x.IsIncome,
                    x.PlannedAmount,
                    x.FirstDueDate,
                    x.DayOfMonth,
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
                    FirstDueDate = x.FirstDueDate,
                    NextDueDate = RecurrenceCalendar.NextMonthlyDueDate(x.FirstDueDate, x.DayOfMonth, today),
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
                .OrderBy(x => x.NextDueDate)
                .ThenBy(x => x.Description)
                .ToList();
        }
    }
}
