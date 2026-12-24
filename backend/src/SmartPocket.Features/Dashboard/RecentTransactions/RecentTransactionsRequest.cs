namespace SmartPocket.Features.Dashboard.RecentTransactions
{
    public record RecentTransactionsRequest(int Count = 5, int AccountId = 0);
}
