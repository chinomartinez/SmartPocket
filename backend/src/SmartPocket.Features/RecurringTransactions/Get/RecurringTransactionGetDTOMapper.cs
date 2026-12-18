using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Currencies;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Icons;

namespace SmartPocket.Features.RecurringTransactions.Get
{
    /// <summary>
    /// Arma los datos de una regla que comparten el listado y el detalle.
    /// </summary>
    public static class RecurringTransactionGetDTOMapper
    {
        public static T ToRuleDTO<T>(RuleTimelineRow rule, RuleTimelineSummary summary)
            where T : RecurringTransactionGetDTO, new()
        {
            var pattern = rule.Pattern;
            var template = rule.Template;

            return new T
            {
                Id = rule.Id,
                Description = template.Description,
                IsIncome = template.IsIncome,
                PlannedAmount = template.Amount,
                Frequency = pattern.Frequency,
                Interval = pattern.Interval,
                DaysOfWeek = [.. pattern.DaysOfWeek ?? []],
                DaysOfMonth = [.. pattern.DaysOfMonth ?? []],
                StartDate = pattern.StartDate,
                EndDate = pattern.EndDate,
                OccurrenceCount = pattern.OccurrenceCount,
                Status = summary.Status,
                CancelledOn = rule.CancelledOn,
                NextOccurrenceDate = summary.NextOccurrenceDate,
                OverdueCount = summary.OverdueCount,
                Currency = CurrencyItemDTOMapper.GetByCode(template.CurrencyCode),
                Account = new()
                {
                    Id = template.AccountId,
                    Name = template.AccountName,
                    Icon = new IconDTO { Code = template.AccountIconCode, ColorHex = template.AccountIconColorHex },
                },
                Category = new()
                {
                    Id = template.CategoryId,
                    Name = template.CategoryName,
                    Icon = new IconDTO { Code = template.CategoryIconCode, ColorHex = template.CategoryIconColorHex },
                },
            };
        }
    }
}
