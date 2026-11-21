using SmartPocket.Features.Currencies;
using SmartPocket.Features.Shared.Icons;
using SmartPocket.SharedKernel.DTOs;

namespace SmartPocket.Features.RecurringTransactions.Get
{
    public class RecurringTransactionGetDTO : BaseDTO<int>
    {
        public string Description { get; set; } = default!;
        public bool IsIncome { get; set; }
        public decimal PlannedAmount { get; set; }
        public DateOnly FirstDueDate { get; set; }
        public DateOnly NextDueDate { get; set; }
        public CurrencyItemDTO Currency { get; set; } = default!;
        public RecurringTransactionAccountDTO Account { get; set; } = default!;
        public RecurringTransactionCategoryDTO Category { get; set; } = default!;
    }

    public class RecurringTransactionAccountDTO
    {
        public int Id { get; set; }
        public string Name { get; set; } = default!;
        public IconDTO Icon { get; set; } = default!;
    }

    public class RecurringTransactionCategoryDTO
    {
        public int Id { get; set; }
        public string Name { get; set; } = default!;
        public IconDTO Icon { get; set; } = default!;
    }
}
