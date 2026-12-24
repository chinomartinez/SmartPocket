/**
 * Transaction Service
 * Servicio para gestión de transacciones
 */
import type {
  ManualTransactionCreateCommand,
  ManualTransactionCreateResponse,
  ManualTransactionGetByIdDTO,
  TransactionRowDTO,
  TransactionListRequest,
} from "./transactionTypes";
import { spApiClient } from "@/api/spApiClient";

const BASE_PATH = "/transactions";

export const transactionService = {
  /**
   * Obtener una transacción manual por ID
   */
  getManualById: async (id: number) => {
    const response = await spApiClient.get<ManualTransactionGetByIdDTO>(`${BASE_PATH}/${id}`);
    return response.data;
  },

  /**
   * Obtener listado de transacciones con filtros
   * @param filters Filtros para el listado (cuenta, tipo, fechas, búsqueda)
   */
  getList: async (filters: TransactionListRequest) => {
    const response = await spApiClient.get<TransactionRowDTO[]>(`${BASE_PATH}/list`, {
      params: {
        accountId: filters.accountId,
        isIncome: filters.isIncome,
        from: filters.from,
        to: filters.to,
        search: filters.search,
      },
    });
    return response.data;
  },

  /**
   * Crear una transacción manual
   */
  createManual: async (data: ManualTransactionCreateCommand) => {
    const response = await spApiClient.post<ManualTransactionCreateResponse>(BASE_PATH, data);
    return response.data;
  },

  /**
   * Actualizar una transacción manual
   * Nota: Backend usa ManualTransactionCreateCommand en el body,
   * el ID se pasa como route parameter
   */
  updateManual: async (id: number, data: ManualTransactionCreateCommand) => {
    await spApiClient.put(`${BASE_PATH}/${id}`, data);
  },

  /**
   * Eliminar una transacción manual
   */
  deleteManual: async (id: number) => {
    await spApiClient.delete<void>(`${BASE_PATH}/${id}`);
  },
};
