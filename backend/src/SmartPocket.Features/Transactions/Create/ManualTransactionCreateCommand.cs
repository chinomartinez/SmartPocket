namespace SmartPocket.Features.Transactions.Create
{
    public class ManualTransactionCreateCommand
    {
        public int AccountId { get; set; }
        public int CategoryId { get; set; }

        public decimal Amount { get; set; }

        public DateOnly EffectiveDate { get; set; }
        public string? Description { get; set; }
        public bool IsIncome { get; set; }
    }
}
