using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.RecurringTransactions.Shared;
using SmartPocket.Features.Shared.Clock;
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

        public async Task<ResultWithErrors<List<OccurrenceItemDTO>>> GetUpcoming(
            RecurringTransactionUpcomingRequest request,
            CancellationToken cancellationToken)
        {
            var validation = await _validator.ValidateCommand(request, cancellationToken);
            if (validation.IsNotValid) return validation.Errors;

            var today = _userClock.Today();

            var rules = await _smartPocketContext.Query<RecurringTransaction>()
                .SelectTimelineRows()
                .ToListAsync(cancellationToken);

            // Las guardadas que se muestran (todas las Vencidas y las del período) y, con "Después de
            // N veces", todas las de la regla, porque cuentan para el fin.
            var storedByRule = (await _smartPocketContext.Query<RecurringTransactionOccurrence>()
                    .Where(x => (x.DueDate <= request.To && (x.DueDate >= today || x.Status == OccurrenceStatus.Pending))
                        || x.RecurringTransaction.OccurrenceCount != null)
                    .SelectStoredRows()
                    .ToListAsync(cancellationToken))
                .ToLookup(x => x.RecurringTransactionId);

            return rules
                .SelectMany(rule =>
                {
                    var ruleOccurrences = storedByRule[rule.Id].ToList();
                    var storedByDate = ruleOccurrences.ToDictionary(x => x.DueDate);

                    return RecurrenceTimeline.Build(
                            rule.Pattern,
                            ruleOccurrences.Select(x => x.ToTimelineOccurrence()),
                            today)
                        .TakeWhile(occurrence => occurrence.DueDate <= request.To)
                        .Where(occurrence => occurrence.DueDate >= today || occurrence.Status == OccurrenceStatus.Pending)
                        .Select(occurrence => OccurrenceRows.ToItem(
                            rule,
                            occurrence,
                            storedByDate.GetValueOrDefault(occurrence.DueDate),
                            today));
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
        private static bool Matches(OccurrenceItemDTO item, RecurringTransactionUpcomingRequest request)
        {
            var search = request.Search?.Trim();

            return (request.IsIncome is not { } isIncome || item.IsIncome == isIncome)
                && (request.AccountId is not { } accountId || item.Account.Id == accountId)
                && (request.CategoryId is not { } categoryId || item.Category.Id == categoryId)
                && (string.IsNullOrEmpty(search)
                    || item.Description.Contains(search, StringComparison.InvariantCultureIgnoreCase));
        }
    }
}
