using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.Reports.Shared;
using SmartPocket.Features.Shared.Clock;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Results;

namespace SmartPocket.Features.Reports.Evolution
{
    /// <summary>
    /// Ingresos y gastos de cada período, desde el de la primera transacción que cuenta hasta el
    /// actual. Los períodos sin transacciones van en cero. Si no hay ninguna transacción, no hay períodos.
    /// Con un grupo elegido suma solo sus transacciones de ese tipo, sin cambiar los períodos.
    /// </summary>
    public class ReportEvolutionQueryHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IValidator<ReportEvolutionRequest> _validator;
        private readonly UserClock _userClock;

        public ReportEvolutionQueryHandler(
            ISmartPocketContext smartPocketContext,
            IValidator<ReportEvolutionRequest> validator,
            UserClock userClock)
        {
            _smartPocketContext = smartPocketContext;
            _validator = validator;
            _userClock = userClock;
        }

        public async Task<ResultWithErrors<List<ReportEvolutionPeriodDTO>>> Get(
            ReportEvolutionRequest request,
            CancellationToken cancellationToken)
        {
            var validation = await _validator.ValidateCommand(request, cancellationToken);
            if (validation.IsNotValid) return validation.Errors;

            var counted = ReportTransactions.QueryCounted(_smartPocketContext, request.AccountIds);

            // Antes de filtrar por el grupo: el rango es el de todas las transacciones
            var firstDate = await counted.MinAsync(x => (DateOnly?)x.EffectiveDate, cancellationToken);
            if (firstDate == null) return new List<ReportEvolutionPeriodDTO>();

            if (request.Group != null)
            {
                counted = counted
                    .Where(request.Group.Contains())
                    .Where(x => x.IsIncome == request.IsIncome);
            }

            var byYear = request.Grouping == ReportGrouping.Year;

            var totals = await counted
                .GroupBy(x => new { x.EffectiveDate.Year, Month = byYear ? 1 : x.EffectiveDate.Month })
                .Select(g => new
                {
                    g.Key.Year,
                    g.Key.Month,
                    Income = g.Sum(x => x.IsIncome ? x.Amount : 0),
                    Expense = g.Sum(x => x.IsIncome ? 0 : x.Amount),
                })
                .ToDictionaryAsync(x => new DateOnly(x.Year, x.Month, 1), cancellationToken);

            var periods = new List<ReportEvolutionPeriodDTO>();
            var currentPeriod = request.Grouping.PeriodStartOf(_userClock.Today());

            for (var period = request.Grouping.PeriodStartOf(firstDate.Value);
                period <= currentPeriod;
                period = request.Grouping.NextPeriodStart(period))
            {
                var total = totals.GetValueOrDefault(period);

                periods.Add(new ReportEvolutionPeriodDTO
                {
                    PeriodStart = period,
                    Income = total?.Income ?? 0,
                    Expense = total?.Expense ?? 0,
                });
            }

            return periods;
        }
    }
}
