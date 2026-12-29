using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartPocket.Features.Abstractions.Handlers;
using SmartPocket.Features.Reports.Shared;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Features.Transactions.Shared;
using SmartPocket.Persistence;
using SmartPocket.SharedKernel.Results;

namespace SmartPocket.Features.Reports.GroupTransactions
{
    /// <summary>
    /// Las transacciones de un grupo del desglose en un período, de la más nueva a la más vieja. Suman
    /// el monto del grupo en el desglose.
    /// </summary>
    public class ReportGroupTransactionsQueryHandler : IHandler
    {
        private readonly ISmartPocketContext _smartPocketContext;
        private readonly IValidator<ReportGroupTransactionsRequest> _validator;

        public ReportGroupTransactionsQueryHandler(
            ISmartPocketContext smartPocketContext,
            IValidator<ReportGroupTransactionsRequest> validator)
        {
            _smartPocketContext = smartPocketContext;
            _validator = validator;
        }

        public async Task<ResultWithErrors<List<TransactionRowDTO>>> Get(
            ReportGroupTransactionsRequest request,
            CancellationToken cancellationToken)
        {
            var validation = await _validator.ValidateCommand(request, cancellationToken);
            if (validation.IsNotValid) return validation.Errors;

            return await ReportTransactions.QueryCounted(_smartPocketContext, request.AccountIds)
                .InPeriod(request.Grouping, request.PeriodStart)
                .Where(request.Group!.Contains())
                .Where(x => x.IsIncome == request.IsIncome)
                .OrderByDescending(x => x.EffectiveDate)
                .ThenByDescending(x => x.CreatedAt)
                // CreatedAt no guarda fracciones de segundo
                .ThenByDescending(x => x.Id)
                .SelectRows(_smartPocketContext)
                .ToListAsync(cancellationToken);
        }
    }
}
