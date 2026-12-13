/**
 * Recurring Transaction Service
 * Servicio para gestión de reglas de transacciones recurrentes
 */
import type {
  RecurrencePatternRequest,
  RecurrencePreviewResponse,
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
   * Crear una regla con su patrón de recurrencia
   */
  create: async (data: RecurringTransactionCreateCommand) => {
    const response = await spApiClient.post<RecurringTransactionCreateResponse>(BASE_PATH, data);
    return response.data;
  },

  /**
   * Calcular el primer vencimiento y los siguientes de un patrón sin persistir
   */
  preview: async (data: RecurrencePatternRequest) => {
    const response = await spApiClient.post<RecurrencePreviewResponse>(
      `${BASE_PATH}/preview`,
      data,
    );
    return response.data.dueDates;
  },
};
