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
    /// Próximos: las ocurrencias de todas las reglas desde hoy hasta la fecha elegida.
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

            var query = _smartPocketContext.Query<RecurringTransaction>();

            if (request.IsIncome is { } isIncome)
                query = query.Where(x => x.Category.IsIncome == isIncome);

            if (request.AccountId is { } accountId)
                query = query.Where(x => x.AccountId == accountId);

            if (request.CategoryId is { } categoryId)
                query = query.Where(x => x.CategoryId == categoryId);

            var rules = await query
                .Select(x => new
                {
                    x.Id,
                    x.Description,
                    x.Category.IsIncome,
                    x.PlannedAmount,
                    x.Frequency,
                    x.Interval,
                    x.DaysOfWeek,
                    x.DaysOfMonth,
                    x.StartDate,
                    x.EndDate,
                    x.OccurrenceCount,
                    Account = new
                    {
                        x.AccountId,
                        x.Account.Name,
                        x.Account.CurrencyCode,
                        x.Account.Icon.Code,
                        x.Account.Icon.ColorHex,
                    },
                    Category = new
                    {
                        x.CategoryId,
                        x.Category.Name,
                        x.Category.Icon.Code,
                        x.Category.Icon.ColorHex,
                    },
                })
                .ToListAsync(cancellationToken);

            // La búsqueda se hace en memoria: lower() de SQLite solo pasa a minúscula las letras
            // ASCII, y no encontraría "ÁREA" buscando "área".
            var search = request.Search?.Trim();

            return rules
                .Where(rule => string.IsNullOrEmpty(search)
                    || rule.Description.Contains(search, StringComparison.InvariantCultureIgnoreCase))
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

                    // Todavía no se guardan ocurrencias: todo lo que viene es Programada.
                    return RecurrenceTimeline.Build(pattern, [], today)
                        .Where(occurrence => occurrence.DueDate >= today)
                        .TakeWhile(occurrence => occurrence.DueDate <= request.To)
                        .Select(occurrence => new RecurringTransactionUpcomingItemDTO
                        {
                            RecurringTransactionId = rule.Id,
                            DueDate = occurrence.DueDate,
                            Status = occurrence.Status,
                            Description = rule.Description,
                            IsIncome = rule.IsIncome,
                            PlannedAmount = rule.PlannedAmount,
                            Currency = CurrencyItemDTOMapper.GetByCode(rule.Account.CurrencyCode),
                            Account = new()
                            {
                                Id = rule.Account.AccountId,
                                Name = rule.Account.Name,
                                Icon = new IconDTO { Code = rule.Account.Code, ColorHex = rule.Account.ColorHex },
                            },
                            Category = new()
                            {
                                Id = rule.Category.CategoryId,
                                Name = rule.Category.Name,
                                Icon = new IconDTO { Code = rule.Category.Code, ColorHex = rule.Category.ColorHex },
                            },
                        });
                })
                .OrderBy(x => x.DueDate)
                .ThenBy(x => x.Description)
                .ThenBy(x => x.RecurringTransactionId)
                .ToList();
        }
    }
}
