using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Transactions;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.Reports.Shared;
using SmartPocket.Features.Shared.Icons;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Results;

namespace SmartPocket.Features.Reports.Breakdown
{
    /// <summary>
    /// Los gastos o los ingresos de un período repartidos en grupos, de mayor a menor monto.
    /// </summary>
    public class ReportBreakdownQueryHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IValidator<ReportBreakdownRequest> _validator;

        public ReportBreakdownQueryHandler(
            ISmartPocketContext smartPocketContext,
            IValidator<ReportBreakdownRequest> validator)
        {
            _smartPocketContext = smartPocketContext;
            _validator = validator;
        }

        public async Task<ResultWithErrors<List<ReportBreakdownGroupDTO>>> Get(
            ReportBreakdownRequest request,
            CancellationToken cancellationToken)
        {
            var validation = await _validator.ValidateCommand(request, cancellationToken);
            if (validation.IsNotValid) return validation.Errors;

            return await ReportTransactions.QueryCounted(_smartPocketContext, request.AccountIds)
                .InPeriod(request.Grouping, request.PeriodStart)
                .Where(x => x.IsIncome == request.IsIncome)
                .GroupBy(ReportGroup.Of)
                .Select(g => new { g.Key.Kind, g.Key.CategoryId, Amount = g.Sum(x => x.Amount) })
                .LeftJoin(
                    _smartPocketContext.Query<Category>(),
                    total => total.CategoryId,
                    category => (int?)category.Id,
                    (total, category) => new { total.Kind, total.Amount, Category = category })
                .OrderByDescending(x => x.Amount)
                .ThenBy(x => x.Kind)
                .ThenBy(x => x.Category!.Name)
                .Select(x => new ReportBreakdownGroupDTO
                {
                    Kind = x.Kind,
                    Amount = x.Amount,
                    Category = x.Category == null
                        ? null
                        : new ReportBreakdownCategoryDTO
                        {
                            Id = x.Category.Id,
                            Name = x.Category.Name,
                            Icon = new IconDTO
                            {
                                Code = x.Category.Icon.Code,
                                ColorHex = x.Category.Icon.ColorHex,
                            },
                        },
                })
                .ToListAsync(cancellationToken);
        }
    }
}
