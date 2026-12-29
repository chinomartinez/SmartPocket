using FluentValidation;
using SmartPocket.Domain.Accounts;
using SmartPocket.Features.Reports.Shared;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;

namespace SmartPocket.Features.Reports.Evolution
{
    public class ReportEvolutionRequestValidator : AbstractValidator<ReportEvolutionRequest>
    {
        public ReportEvolutionRequestValidator(ISmartPocketContext context)
        {
            RuleFor(x => x.AccountIds)
                .CascadeStop()
                .ReportAccounts(context.Query<Account>());

            RuleFor(x => x.Grouping).ValidReportGrouping();

            RuleFor(x => x.Group!).SetValidator(new ReportGroupValidator());
        }
    }
}
