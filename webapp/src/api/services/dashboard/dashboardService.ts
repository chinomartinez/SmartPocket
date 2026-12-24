import { spApiClient } from "@/api/spApiClient";
import type {
  AccountBalancesResponse,
  MonthlyBalanceDTO,
  UpcomingRuleDTO,
} from "./dashboardTypes";
import type { TransactionRowDTO } from "@/api/services/transactions/transactionTypes";

const BASE_PATH = "/dashboard";

export const dashboardService = {
  getAccountBalances: async (accountId: number) => {
    const response = await spApiClient.get<AccountBalancesResponse>(`${BASE_PATH}/accountBalances`, {
      params: { accountId },
    });
    return response.data;
  },

  getMonthlyMetrics: async (accountId: number) => {
    const response = await spApiClient.get<MonthlyBalanceDTO>(`${BASE_PATH}/monthlybalances`, {
      params: { accountId },
    });
    return response.data;
  },

  /**
   * Obtener las últimas transacciones de la cuenta
   * @param count Cantidad de transacciones a obtener (default: 5)
   */
  getRecentTransactions: async (count: number = 5, accountId?: number) => {
    const response = await spApiClient.get<TransactionRowDTO[]>(
      `${BASE_PATH}/recenttransactions`,
      { params: { count, accountId } },
    );
    return response.data;
  },

  /**
   * Obtener hasta 5 reglas Activas de la cuenta, cada una con lo de hoy sin resolver o lo próximo
   * Programado y su cantidad de Vencidas
   */
  getUpcomingRules: async (accountId: number) => {
    const response = await spApiClient.get<UpcomingRuleDTO[]>(
      `${BASE_PATH}/upcomingoccurrences`,
      { params: { accountId } },
    );
    return response.data;
  },
};
