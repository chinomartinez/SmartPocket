/**
 * Report Service
 * Servicio de las consultas de Reportes
 */
import type { TransactionRowDTO } from "@/api/services/transactions/transactionTypes";
import { spApiClient } from "@/api/spApiClient";
import type {
  ReportBreakdownGroupDTO,
  ReportBreakdownRequest,
  ReportEvolutionPeriodDTO,
  ReportEvolutionRequest,
  ReportGroup,
  ReportGroupTransactionsRequest,
} from "./reportTypes";

const BASE_PATH = "/reports";

export const reportService = {
  /**
   * Obtener los ingresos y gastos de cada período, desde la primera transacción de las cuentas hasta
   * el período actual, con los vacíos en cero. Sin transacciones, la lista viene vacía. Con un grupo
   * elegido cambian los montos, no los períodos
   */
  getEvolution: async (request: ReportEvolutionRequest) => {
    const response = await spApiClient.get<ReportEvolutionPeriodDTO[]>(`${BASE_PATH}/evolution`, {
      params: {
        accountIds: request.accountIds,
        grouping: request.grouping,
        ...(request.selection && {
          isIncome: request.selection.isIncome,
          ...getGroupParams(request.selection.group),
        }),
      },
    });
    return response.data;
  },

  /**
   * Obtener los gastos o los ingresos de un período repartidos en grupos, de mayor a menor monto.
   * Si el período no tiene, la lista viene vacía
   */
  getBreakdown: async (request: ReportBreakdownRequest) => {
    const response = await spApiClient.get<ReportBreakdownGroupDTO[]>(`${BASE_PATH}/breakdown`, {
      params: {
        accountIds: request.accountIds,
        grouping: request.grouping,
        periodStart: request.periodStart,
        isIncome: request.isIncome,
      },
    });
    return response.data;
  },

  /**
   * Obtener las transacciones de un grupo del desglose en un período, de la más nueva a la más vieja
   */
  getGroupTransactions: async (request: ReportGroupTransactionsRequest) => {
    const response = await spApiClient.get<TransactionRowDTO[]>(`${BASE_PATH}/transactions`, {
      params: {
        accountIds: request.accountIds,
        grouping: request.grouping,
        periodStart: request.periodStart,
        isIncome: request.isIncome,
        ...getGroupParams(request.group),
      },
    });
    return response.data;
  },
};

/** ASP.NET lee un objeto de la query con el nombre de cada propiedad: group.kind=Transfers */
function getGroupParams(group: ReportGroup) {
  return {
    "group.kind": group.kind,
    ...(group.kind === "Category" && { "group.categoryId": group.categoryId }),
  };
}
