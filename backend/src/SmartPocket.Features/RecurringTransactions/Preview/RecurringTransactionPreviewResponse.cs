namespace SmartPocket.Features.RecurringTransactions.Preview
{
    public record RecurringTransactionPreviewResponse(IReadOnlyList<DateOnly> DueDates);
}
