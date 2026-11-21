namespace SmartPocket.Features.RecurringTransactions.Create
{
    public class RecurringTransactionCreateCommand
    {
        public int AccountId { get; set; }
        public int CategoryId { get; set; }
        public bool IsIncome { get; set; }
        public string Description { get; set; } = default!;
        public decimal PlannedAmount { get; set; }
        public DateOnly FirstDueDate { get; set; }
    }
}
