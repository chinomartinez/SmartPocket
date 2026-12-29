using FluentValidation;
using SmartPocket.Domain.Accounts;
using SmartPocket.Features.Reports.Shared;
using SmartPocket.Features.Shared.Validators;
using SmartPocket.Persistence;

namespace SmartPocket.Features.Reports.GroupTransactions
{
    public class ReportGroupTransactionsRequestValidator : AbstractValidator<ReportGroupTransactionsRequest>
    {
        public ReportGroupTransactionsRequestValidator(ISmartPocketContext context)
        {
            RuleFor(x => x.AccountIds)
                .CascadeStop()
                .ReportAccounts(context.Query<Account>());

            RuleFor(x => x.Grouping).ValidReportGrouping();

            RuleFor(x => x.PeriodStart).ReportPeriodStart();

            RuleFor(x => x.Group!)
                .CascadeStop()
                .NotNull()
                .WithMessage("Elegí un grupo del desglose.")
                .SetValidator(new ReportGroupValidator());
        }
    }
}
