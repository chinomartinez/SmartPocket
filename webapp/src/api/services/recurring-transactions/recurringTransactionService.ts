/**
 * Recurring Transaction Service
 * Servicio para gestión de reglas de transacciones recurrentes
 */
import type {
  RecurringTransactionCreateCommand,
  RecurringTransactionCreateResponse,
  RecurringTransactionGetDTO,
} from "./recurringTransactionTypes";
import { spApiClient } from "@/api/spApiClient";

const BASE_PATH = "/recurringtransactions";

export const recurringTransactionService = {
  /**
   * Obtener las reglas con su próximo vencimiento
   */
  getAll: async () => {
    const response = await spApiClient.get<RecurringTransactionGetDTO[]>(BASE_PATH);
    return response.data;
  },

  /**
   * Crear una regla mensual
   */
  create: async (data: RecurringTransactionCreateCommand) => {
    const response = await spApiClient.post<RecurringTransactionCreateResponse>(BASE_PATH, data);
    return response.data;
  },
};
