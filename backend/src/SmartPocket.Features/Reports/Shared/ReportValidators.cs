using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartPocket.Domain.Accounts;

namespace SmartPocket.Features.Reports.Shared
{
    public static class ReportValidators
    {
        /// <summary>
        /// Las cuentas elegidas: al menos una, que existan y que sean de la misma moneda. Es la garantía
        /// de que Reportes nunca suma monedas distintas.
        /// </summary>
        public static IRuleBuilderOptions<T, List<int>> ReportAccounts<T>(
            this IRuleBuilder<T, List<int>> ruleBuilder,
            IQueryable<Account> accounts)
        {
            return ruleBuilder
                .NotEmpty()
                .WithMessage("Elegí al menos una cuenta.")
                .MustAsync(async (accountIds, cancel) =>
                {
                    var existing = await accounts.CountAsync(x => accountIds.Contains(x.Id), cancel);
                    return existing == accountIds.Distinct().Count();
                })
                .WithMessage("Alguna de las cuentas elegidas no existe.")
                .MustAsync(async (accountIds, cancel) =>
                {
                    var currencies = await accounts
                        .Where(x => accountIds.Contains(x.Id))
                        .Select(x => x.CurrencyCode)
                        .Distinct()
                        .CountAsync(cancel);
                    return currencies == 1;
                })
                .WithMessage("Las cuentas elegidas tienen que ser de la misma moneda.");
        }

        /// <summary>
        /// La agrupación: por mes o por año.
        /// </summary>
        public static IRuleBuilderOptions<T, ReportGrouping> ValidReportGrouping<T>(
            this IRuleBuilder<T, ReportGrouping> ruleBuilder)
        {
            return ruleBuilder
                .IsInEnum()
                .WithMessage("La agrupación tiene que ser por mes o por año.");
        }

        /// <summary>
        /// El período elegido, por su primer día.
        /// </summary>
        public static IRuleBuilderOptions<T, DateOnly> ReportPeriodStart<T>(
            this IRuleBuilder<T, DateOnly> ruleBuilder)
        {
            return ruleBuilder
                .NotEmpty()
                .WithMessage("Elegí un período.");
        }
    }
}
