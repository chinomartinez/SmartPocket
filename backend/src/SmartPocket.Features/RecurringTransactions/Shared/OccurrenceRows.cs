using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Currencies;
using SmartPocket.Features.RecurringTransactions.Get;
using SmartPocket.Features.Shared.Icons;

namespace SmartPocket.Features.RecurringTransactions.Shared
{
    /// <summary>
    /// Datos que muestra una fila de ocurrencia: de la regla en una Programada, de la copia en una
    /// guardada y del pago en una Confirmada.
    /// </summary>
    public sealed record OccurrenceRowData(
        string Description,
        decimal Amount,
        bool IsIncome,
        int AccountId,
        string AccountName,
        string CurrencyCode,
        string AccountIconCode,
        string AccountIconColorHex,
        int CategoryId,
        string CategoryName,
        string CategoryIconCode,
        string CategoryIconColorHex)
    {
        public RecurringTransactionAccountDTO ToAccountDTO() => new()
        {
            Id = AccountId,
            Name = AccountName,
            Icon = new IconDTO { Code = AccountIconCode, ColorHex = AccountIconColorHex },
        };

        public RecurringTransactionCategoryDTO ToCategoryDTO() => new()
        {
            Id = CategoryId,
            Name = CategoryName,
            Icon = new IconDTO { Code = CategoryIconCode, ColorHex = CategoryIconColorHex },
        };
    }

    /// <summary>
    /// Una regla con lo que hace falta para armar su línea de tiempo y sus filas de Programadas.
    /// </summary>
    public sealed record RuleTimelineRow(
        int Id,
        RecurrencePattern Pattern,
        DateOnly? CancelledOn,
        OccurrenceRowData Template)
    {
        public IEnumerable<TimelineOccurrence> BuildTimeline(IEnumerable<TimelineOccurrence> stored, DateOnly today) =>
            RecurrenceTimeline.Build(Pattern, stored, today, CancelledOn);

        public RuleTimelineSummary Summarize(IEnumerable<TimelineOccurrence> stored, DateOnly today) =>
            RecurrenceTimeline.Summarize(Pattern, stored, today, CancelledOn);
    }

    /// <summary>
    /// Una ocurrencia guardada, con su copia de la plantilla y, si está Confirmada, lo que se pagó.
    /// </summary>
    public sealed record StoredOccurrenceRow(
        int RecurringTransactionId,
        DateOnly DueDate,
        OccurrenceStatus Status,
        OccurrenceConfirmedBy? ConfirmedBy,
        bool AutoConfirmFailed,
        DateOnly? PaymentDate,
        OccurrenceRowData Template,
        OccurrenceRowData? Paid)
    {
        public TimelineOccurrence ToTimelineOccurrence() => new(DueDate, Status);
    }

    /// <summary>
    /// Consultas y armado de las filas de ocurrencia que comparten Próximos, el detalle y el historial.
    /// </summary>
    public static class OccurrenceRows
    {
        public static IQueryable<RuleTimelineRow> SelectTimelineRows(this IQueryable<RecurringTransaction> rules)
        {
            return rules.Select(x => new RuleTimelineRow(
                x.Id,
                new RecurrencePattern(
                    x.Frequency,
                    x.StartDate,
                    x.Interval,
                    x.DaysOfWeek,
                    x.DaysOfMonth,
                    x.EndDate,
                    x.OccurrenceCount),
                x.CancelledOn,
                new OccurrenceRowData(
                    x.Description,
                    x.PlannedAmount,
                    x.Category.IsIncome,
                    x.AccountId,
                    x.Account.Name,
                    x.Account.CurrencyCode,
                    x.Account.Icon.Code,
                    x.Account.Icon.ColorHex,
                    x.CategoryId,
                    x.Category.Name,
                    x.Category.Icon.Code,
                    x.Category.Icon.ColorHex)));
        }

        public static IQueryable<StoredOccurrenceRow> SelectStoredRows(
            this IQueryable<RecurringTransactionOccurrence> occurrences)
        {
            return occurrences.Select(x => new StoredOccurrenceRow(
                x.RecurringTransactionId,
                x.DueDate,
                x.Status,
                x.ConfirmedBy,
                x.AutoConfirmFailed,
                x.Transaction == null ? null : x.Transaction.EffectiveDate,
                // La copia de la plantilla: no cambia al editar la regla (H24).
                new OccurrenceRowData(
                    x.Description,
                    x.PlannedAmount,
                    x.Category.IsIncome,
                    x.AccountId,
                    x.Account.Name,
                    x.Account.CurrencyCode,
                    x.Account.Icon.Code,
                    x.Account.Icon.ColorHex,
                    x.CategoryId,
                    x.Category.Name,
                    x.Category.Icon.Code,
                    x.Category.Icon.ColorHex),
                // Lo que se pagó, en una Confirmada.
                x.Transaction == null
                    ? null
                    : new OccurrenceRowData(
                        x.Transaction.Description ?? x.Description,
                        x.Transaction.Amount,
                        x.Transaction.IsIncome,
                        x.Transaction.AccountId,
                        x.Transaction.Account.Name,
                        x.Transaction.Account.CurrencyCode,
                        x.Transaction.Account.Icon.Code,
                        x.Transaction.Account.Icon.ColorHex,
                        x.Transaction.Category.Id,
                        x.Transaction.Category.Name,
                        x.Transaction.Category.Icon.Code,
                        x.Transaction.Category.Icon.ColorHex)));
        }

        /// <summary>
        /// Arma la fila de una ocurrencia de la línea de tiempo. Una Confirmada se muestra con lo que se
        /// pagó; las demás guardadas, con su copia; una Programada (sin <paramref name="stored"/>), con
        /// los datos actuales de la regla.
        /// </summary>
        public static OccurrenceItemDTO ToItem(
            RuleTimelineRow rule,
            TimelineOccurrence occurrence,
            StoredOccurrenceRow? stored,
            DateOnly today)
        {
            var row = stored is null ? rule.Template : stored.Paid ?? stored.Template;

            return new OccurrenceItemDTO
            {
                RecurringTransactionId = rule.Id,
                DueDate = occurrence.DueDate,
                Status = occurrence.Status,
                ConfirmedBy = stored?.ConfirmedBy,
                AutoConfirmFailed = stored?.AutoConfirmFailed ?? false,
                PaymentDate = stored?.PaymentDate,
                DisappearsOnUndo = occurrence.Status is OccurrenceStatus.Confirmed or OccurrenceStatus.Skipped
                    && occurrence.DueDate > today
                    && !occurrence.IsInCalendar,
                Description = row.Description,
                IsIncome = row.IsIncome,
                Amount = row.Amount,
                Currency = CurrencyItemDTOMapper.GetByCode(row.CurrencyCode),
                Account = row.ToAccountDTO(),
                Category = row.ToCategoryDTO(),
            };
        }
    }
}
