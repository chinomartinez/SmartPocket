import { spApiClient } from "@/api/spApiClient";
import type {
  AccountBalancesResponse,
  MonthlyBalanceDTO,
  UpcomingRuleDTO,
} from "./dashboardTypes";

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
