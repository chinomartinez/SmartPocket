namespace SmartPocket.Features.RecurringTransactions.Preview
{
    /// <param name="DueDates">Las próximas Programadas desde hoy; la primera es el primer vencimiento.</param>
    /// <param name="LastDueDate">Dónde termina la regla: su última fecha, guardada o Programada. Null sin fin.</param>
    /// <param name="RemainingCount">Cuántas Programadas quedan desde hoy. Null sin fin.</param>
    public record RecurringTransactionPreviewResponse(
        IReadOnlyList<DateOnly> DueDates,
        DateOnly? LastDueDate = null,
        int? RemainingCount = null);
}
