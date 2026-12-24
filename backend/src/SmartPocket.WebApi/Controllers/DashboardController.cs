using Microsoft.AspNetCore.Mvc;
using SmartPocket.Features.Dashboard.AccountBalances;
using SmartPocket.Features.Dashboard.MonthlyBalance;
using SmartPocket.Features.Dashboard.RecentTransactions;
using SmartPocket.Features.Dashboard.UpcomingRules;
using SmartPocket.Features.Transactions.Shared;

namespace SmartPocket.WebApi.Controllers
{
    [Route("[controller]")]
    [ApiController]
    public class DashboardController : ControllerBase
    {
        [HttpGet("accountBalances")]
        public async Task<AccountBalancesResponse> GetAccountBalances(
            [FromServices] AccountBalancesQueryHandler queryHandler,
            [FromQuery] int accountId,
            CancellationToken cancellation)
        {
            var response = await queryHandler.Get(accountId, cancellation);
            return response;
        }

        [HttpGet("monthlybalances")]
        public async Task<MonthlyBalanceDTO> GetMonthlyBalances(
            [FromServices] MonthlyBalancesQueryHandler queryHandler,
            [FromQuery] int accountId,
            CancellationToken cancellation)
        {
            var response = await queryHandler.Get(accountId, cancellation);
            return response;
        }

        /// <summary>
        /// Últimas transacciones que se muestran de la cuenta (0 = todas las cuentas), de la más reciente a la más vieja.
        /// </summary>
        [HttpGet("recenttransactions")]
        public async Task<List<TransactionRowDTO>> GetRecentTransactions(
            [FromServices] RecentTransactionsQueryHandler queryHandler,
            [FromQuery] int count = 5,
            [FromQuery] int accountId = 0,
            CancellationToken cancellation = default)
        {
            var request = new RecentTransactionsRequest(count, accountId);
            var response = await queryHandler.Get(request, cancellation);
            return response;
        }

        /// <summary>
        /// Widget de próximos: hasta 5 reglas Activas de la cuenta, cada una con lo de hoy sin resolver
        /// o lo próximo Programado y su cantidad de Vencidas.
        /// </summary>
        [HttpGet("upcomingoccurrences")]
        public async Task<List<UpcomingRuleDTO>> GetUpcomingRules(
            [FromServices] UpcomingRulesQueryHandler queryHandler,
            [FromQuery] int accountId,
            CancellationToken cancellation)
        {
            var response = await queryHandler.Get(accountId, cancellation);
            return response;
        }
    }
}
