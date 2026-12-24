/**
 * Recurring Transaction Service
 * Servicio para gestión de reglas de transacciones recurrentes
 */
import type {
  OccurrencePaymentCommand,
  RecurrencePreviewRequest,
  RecurrencePreviewResponse,
  RecurringTransactionCreateCommand,
  RecurringTransactionCreateResponse,
  RecurringTransactionDetailDTO,
  RecurringTransactionGetDTO,
  RecurringTransactionHistoryRequest,
  RecurringTransactionUpdateCommand,
  OccurrenceItemDTO,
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
   * Obtener el detalle de una regla: sus datos, sus Vencidas, sus próximas fechas y sus pagos
   */
  getById: async (id: number) => {
    const response = await spApiClient.get<RecurringTransactionDetailDTO>(`${BASE_PATH}/${id}`);
    return response.data;
  },

  /**
   * Obtener el historial de una regla: lo resuelto con fecha anterior a hoy, dentro del período
   */
  getHistory: async (id: number, period: RecurringTransactionHistoryRequest) => {
    const response = await spApiClient.get<OccurrenceItemDTO[]>(`${BASE_PATH}/${id}/history`, {
      params: { from: period.from, to: period.to },
    });
    return response.data;
  },

  /**
   * Obtener una ocurrencia guardada, esté o no en el período del historial
   */
  getOccurrence: async (recurringTransactionId: number, dueDate: string) => {
    const response = await spApiClient.get<OccurrenceItemDTO>(
      `${BASE_PATH}/${recurringTransactionId}/occurrences/${dueDate}`,
    );
    return response.data;
  },

  /**
   * Obtener Próximos: todas las Vencidas y las ocurrencias desde hoy hasta la fecha elegida.
   * Los filtros vacíos no se envían.
   */
  getUpcoming: async (filters: UpcomingOccurrencesRequest) => {
    const search = filters.search.trim();
    const response = await spApiClient.get<OccurrenceItemDTO[]>(`${BASE_PATH}/upcoming`, {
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
   * Editar una regla. Lo ya guardado no cambia: solo afecta a las Programadas
   */
  update: async (id: number, data: RecurringTransactionUpdateCommand) => {
    await spApiClient.put(`${BASE_PATH}/${id}`, data);
  },

  /**
   * Eliminar una regla. Sus pagos se conservan como transacciones manuales o, con
   * deleteTransactions, se eliminan también
   */
  remove: async (id: number, deleteTransactions: boolean) => {
    await spApiClient.delete(`${BASE_PATH}/${id}`, { params: { deleteTransactions } });
  },

  /**
   * Cancelar una regla activa: deja de generar fechas posteriores a hoy. Lo guardado se conserva
   */
  cancel: async (id: number) => {
    await spApiClient.post(`${BASE_PATH}/${id}/cancel`);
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
   * Omitir todas las vencidas de una regla: sus Pendientes con fecha anterior a hoy
   */
  skipOverdue: async (recurringTransactionId: number) => {
    await spApiClient.post(`${BASE_PATH}/${recurringTransactionId}/occurrences/skip-overdue`);
  },

  /**
   * Deshacer una Confirmada (borra su transacción) u Omitida: vuelve a Pendiente si ya venció,
   * o a Programada si no, o desaparece si la regla ya no genera esa fecha
   */
  undoOccurrence: async (recurringTransactionId: number, dueDate: string) => {
    await spApiClient.post(`${BASE_PATH}/${recurringTransactionId}/occurrences/${dueDate}/undo`);
  },

  /**
   * Calcular el primer vencimiento y los siguientes de un patrón sin persistir. Al editar, también
   * dónde termina la regla
   */
  preview: async (data: RecurrencePreviewRequest) => {
    const response = await spApiClient.post<RecurrencePreviewResponse>(
      `${BASE_PATH}/preview`,
      data,
    );
    return response.data;
  },
};
