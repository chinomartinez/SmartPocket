using FluentValidation;
using SmartPocket.Domain.Accounts;
using SmartPocket.Features.Reports.Shared;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;

namespace SmartPocket.Features.Reports.Breakdown
{
    public class ReportBreakdownRequestValidator : AbstractValidator<ReportBreakdownRequest>
    {
        public ReportBreakdownRequestValidator(ISmartPocketContext context)
        {
            RuleFor(x => x.AccountIds)
                .CascadeStop()
                .ReportAccounts(context.Query<Account>());

            RuleFor(x => x.Grouping).ValidReportGrouping();

            RuleFor(x => x.PeriodStart).ReportPeriodStart();
        }
    }
}
