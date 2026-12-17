using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.Currencies;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Features.Shared.Icons;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Results;

namespace SmartPocket.Features.RecurringTransactions.Upcoming
{
    /// <summary>
    /// Próximos: todas las Vencidas, cualquiera sea el período, y las ocurrencias de todas las
    /// reglas desde hoy hasta la fecha elegida.
    /// </summary>
    public class RecurringTransactionUpcomingQueryHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IValidator<RecurringTransactionUpcomingRequest> _validator;
        private readonly UserClock _userClock;

        public RecurringTransactionUpcomingQueryHandler(
            ISmartPocketContext smartPocketContext,
            IValidator<RecurringTransactionUpcomingRequest> validator,
            UserClock userClock)
        {
            _smartPocketContext = smartPocketContext;
            _validator = validator;
            _userClock = userClock;
        }

        public async Task<ResultWithErrors<List<RecurringTransactionUpcomingItemDTO>>> GetUpcoming(
            RecurringTransactionUpcomingRequest request,
            CancellationToken cancellationToken)
        {
            var validation = await _validator.ValidateCommand(request, cancellationToken);
            if (validation.IsNotValid) return validation.Errors;

            var today = _userClock.Today();

            var rules = await _smartPocketContext.Query<RecurringTransaction>()
                .Select(x => new
                {
                    x.Id,
                    x.Frequency,
                    x.Interval,
                    x.DaysOfWeek,
                    x.DaysOfMonth,
                    x.StartDate,
                    x.EndDate,
                    x.OccurrenceCount,
                    Template = new RowData(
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
                })
                .ToListAsync(cancellationToken);

            // Las guardadas que se muestran: todas las Vencidas y las del período.
            var storedOccurrences = await _smartPocketContext.Query<RecurringTransactionOccurrence>()
                .Where(x => x.DueDate <= request.To
                    && (x.DueDate >= today || x.Status == OccurrenceStatus.Pending))
                .Select(x => new
                {
                    x.RecurringTransactionId,
                    x.DueDate,
                    x.Status,
                    x.ConfirmedBy,
                    x.AutoConfirmFailed,
                    PaymentDate = x.Transaction == null ? (DateOnly?)null : x.Transaction.EffectiveDate,
                    // La copia de la plantilla: no cambia al editar la regla (H24).
                    Template = new RowData(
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
                    Paid = x.Transaction == null
                        ? null
                        : new RowData(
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
                            x.Transaction.Category.Icon.ColorHex),
                })
                .ToListAsync(cancellationToken);

            var storedByRule = storedOccurrences.ToLookup(x => x.RecurringTransactionId);

            return rules
                .SelectMany(rule =>
                {
                    var pattern = new RecurrencePattern(
                        rule.Frequency,
                        rule.StartDate,
                        rule.Interval,
                        rule.DaysOfWeek,
                        rule.DaysOfMonth,
                        rule.EndDate,
                        rule.OccurrenceCount);

                    var ruleOccurrences = storedByRule[rule.Id].ToList();
                    var storedByDate = ruleOccurrences.ToDictionary(x => x.DueDate);

                    // Las Confirmadas se muestran con lo pagado; las demás guardadas, con su copia;
                    // las Programadas, con la regla.
                    return RecurrenceTimeline.Build(
                            pattern,
                            ruleOccurrences.Select(x => new TimelineOccurrence(x.DueDate, x.Status)),
                            today)
                        .TakeWhile(occurrence => occurrence.DueDate <= request.To)
                        .Select(occurrence =>
                        {
                            var stored = storedByDate.GetValueOrDefault(occurrence.DueDate);

                            return ToItem(
                                rule.Id,
                                occurrence,
                                today,
                                stored is null ? rule.Template : stored.Paid ?? stored.Template,
                                stored?.ConfirmedBy,
                                stored?.AutoConfirmFailed ?? false,
                                stored?.PaymentDate);
                        });
                })
                .Where(item => Matches(item, request))
                .OrderBy(x => x.DueDate)
                .ThenBy(x => x.Description)
                .ThenBy(x => x.RecurringTransactionId)
                .ToList();
        }

        /// <summary>
        /// Los filtros se aplican a lo que muestra la fila: lo pagado en una Confirmada y la copia
        /// en las demás guardadas.
        /// La búsqueda se hace en memoria: lower() de SQLite solo pasa a minúscula las letras
        /// ASCII, y no encontraría "ÁREA" buscando "área".
        /// </summary>
        private static bool Matches(RecurringTransactionUpcomingItemDTO item, RecurringTransactionUpcomingRequest request)
        {
            var search = request.Search?.Trim();

            return (request.IsIncome is not { } isIncome || item.IsIncome == isIncome)
                && (request.AccountId is not { } accountId || item.Account.Id == accountId)
                && (request.CategoryId is not { } categoryId || item.Category.Id == categoryId)
                && (string.IsNullOrEmpty(search)
                    || item.Description.Contains(search, StringComparison.InvariantCultureIgnoreCase));
        }

        private static RecurringTransactionUpcomingItemDTO ToItem(
            int ruleId,
            TimelineOccurrence occurrence,
            DateOnly today,
            RowData row,
            OccurrenceConfirmedBy? confirmedBy,
            bool autoConfirmFailed,
            DateOnly? paymentDate)
        {
            return new RecurringTransactionUpcomingItemDTO
            {
                RecurringTransactionId = ruleId,
                DueDate = occurrence.DueDate,
                Status = occurrence.Status,
                ConfirmedBy = confirmedBy,
                AutoConfirmFailed = autoConfirmFailed,
                PaymentDate = paymentDate,
                DisappearsOnUndo = occurrence.Status is OccurrenceStatus.Confirmed or OccurrenceStatus.Skipped
                    && occurrence.DueDate > today
                    && !occurrence.IsInCalendar,
                Description = row.Description,
                IsIncome = row.IsIncome,
                Amount = row.Amount,
                Currency = CurrencyItemDTOMapper.GetByCode(row.CurrencyCode),
                Account = new()
                {
                    Id = row.AccountId,
                    Name = row.AccountName,
                    Icon = new IconDTO { Code = row.AccountIconCode, ColorHex = row.AccountIconColorHex },
                },
                Category = new()
                {
                    Id = row.CategoryId,
                    Name = row.CategoryName,
                    Icon = new IconDTO { Code = row.CategoryIconCode, ColorHex = row.CategoryIconColorHex },
                },
            };
        }

        /// <summary>
        /// Datos que muestra una fila: de la regla en una Programada, de la copia en una guardada y
        /// del pago en una Confirmada.
        /// </summary>
        private sealed record RowData(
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
            string CategoryIconColorHex);
    }
}
