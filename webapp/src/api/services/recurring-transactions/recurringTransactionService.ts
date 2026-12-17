/**
 * Recurring Transaction Service
 * Servicio para gestión de reglas de transacciones recurrentes
 */
import type {
  OccurrencePaymentCommand,
  RecurrencePatternRequest,
  RecurrencePreviewResponse,
  RecurringTransactionCreateCommand,
  RecurringTransactionCreateResponse,
  RecurringTransactionGetDTO,
  UpcomingOccurrenceDTO,
  UpcomingOccurrencesRequest,
} from "./recurringTransactionTypes";
import { spApiClient } from "@/api/spApiClient";

const BASE_PATH = "/recurringtransactions";

export const recurringTransactionService = {
  /**
   * Obtener las reglas con su estado, su próxima ocurrencia y sus Vencidas
   */
  getAll: async () => {
    const response = await spApiClient.get<RecurringTransactionGetDTO[]>(BASE_PATH);
    return response.data;
  },

  /**
   * Obtener Próximos: todas las Vencidas y las ocurrencias desde hoy hasta la fecha elegida.
   * Los filtros vacíos no se envían.
   */
  getUpcoming: async (filters: UpcomingOccurrencesRequest) => {
    const search = filters.search.trim();
    const response = await spApiClient.get<UpcomingOccurrenceDTO[]>(`${BASE_PATH}/upcoming`, {
      params: {
        to: filters.to,
        ...(filters.isIncome !== null && { isIncome: filters.isIncome }),
        ...(filters.accountId !== null && { accountId: filters.accountId }),
        ...(filters.categoryId !== null && { categoryId: filters.categoryId }),
        ...(search && { search }),
      },
    });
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
   * Confirmar una ocurrencia (Pendiente, Vencida, Omitida o, por adelantado, Programada) con el pago real
   */
  confirmOccurrence: async (
    recurringTransactionId: number,
    dueDate: string,
    data: OccurrencePaymentCommand,
  ) => {
    await spApiClient.post(
      `${BASE_PATH}/${recurringTransactionId}/occurrences/${dueDate}/confirm`,
      data,
    );
  },

  /**
   * Editar la transacción de una Confirmada con el pago corregido. La copia de la plantilla no cambia
   */
  updateOccurrenceTransaction: async (
    recurringTransactionId: number,
    dueDate: string,
    data: OccurrencePaymentCommand,
  ) => {
    await spApiClient.put(
      `${BASE_PATH}/${recurringTransactionId}/occurrences/${dueDate}/transaction`,
      data,
    );
  },

  /**
   * Omitir una ocurrencia (Programada, Pendiente, Vencida o Confirmada, que borra su transacción)
   */
  skipOccurrence: async (recurringTransactionId: number, dueDate: string) => {
    await spApiClient.post(`${BASE_PATH}/${recurringTransactionId}/occurrences/${dueDate}/skip`);
  },

  /**
   * Deshacer una Confirmada (borra su transacción) u Omitida: vuelve a Pendiente si ya venció,
   * o a Programada si no, o desaparece si la regla ya no genera esa fecha
   */
  undoOccurrence: async (recurringTransactionId: number, dueDate: string) => {
    await spApiClient.post(`${BASE_PATH}/${recurringTransactionId}/occurrences/${dueDate}/undo`);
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
