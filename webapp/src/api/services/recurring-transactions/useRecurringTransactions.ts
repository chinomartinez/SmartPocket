/**
 * Recurring Transactions Hooks
 * Custom hooks para transacciones recurrentes con TanStack Query
 */

import {
  keepPreviousData,
  type QueryClient,
  skipToken,
  useMutation,
  useQuery,
  useQueryClient,
} from "@tanstack/react-query";
import { retryUnlessNotFound } from "@/api/queryRetry";
import { recurringTransactionService } from "@/api/services/recurring-transactions/recurringTransactionService";
import { accountKeys } from "@/api/services/accounts/useAccounts";
import { dashboardKeys } from "@/api/services/dashboard/useDashboard";
import { reportKeys } from "@/api/services/reports/useReports";
import { transactionKeys } from "@/api/services/transactions/useTransactions";
import type {
  OccurrenceItemDTO,
  OccurrencePaymentCommand,
  RecurrencePreviewRequest,
  RecurringTransactionCreateCommand,
  RecurringTransactionDetailDTO,
  RecurringTransactionHistoryRequest,
  RecurringTransactionUpdateCommand,
  UpcomingOccurrencesRequest,
} from "@/api/services/recurring-transactions/recurringTransactionTypes";
import type { ApiError } from "@/api/types";

// ============================================================================
// Query Keys
// ============================================================================

export const recurringTransactionKeys = {
  all: ["recurring-transactions"] as const,
  lists: () => [...recurringTransactionKeys.all, "list"] as const,
  list: () => [...recurringTransactionKeys.lists()] as const,
  details: () => [...recurringTransactionKeys.all, "detail"] as const,
  detail: (id: number) => [...recurringTransactionKeys.details(), id] as const,
  histories: () => [...recurringTransactionKeys.all, "history"] as const,
  history: (id: number, period: RecurringTransactionHistoryRequest) =>
    [...recurringTransactionKeys.histories(), id, period] as const,
  occurrences: () => [...recurringTransactionKeys.all, "occurrence"] as const,
  occurrence: (id: number, dueDate: string | null) =>
    [...recurringTransactionKeys.occurrences(), id, dueDate] as const,
  upcomings: () => [...recurringTransactionKeys.all, "upcoming"] as const,
  upcoming: (filters: UpcomingOccurrencesRequest) =>
    [...recurringTransactionKeys.upcomings(), filters] as const,
  previews: () => [...recurringTransactionKeys.all, "preview"] as const,
  preview: (pattern: RecurrencePreviewRequest | null) =>
    [...recurringTransactionKeys.previews(), pattern] as const,
};

// ============================================================================
// Queries
// ============================================================================

/**
 * Lo que invalida una mutación que crea, cambia o borra transacciones: también saldos,
 * Transacciones, el dashboard y Reportes.
 */
function invalidateAfterTransactionChange(queryClient: QueryClient) {
  queryClient.invalidateQueries({ queryKey: recurringTransactionKeys.all });
  queryClient.invalidateQueries({ queryKey: transactionKeys.all });
  queryClient.invalidateQueries({ queryKey: accountKeys.all });
  queryClient.invalidateQueries({ queryKey: dashboardKeys.all });
  queryClient.invalidateQueries({ queryKey: reportKeys.all });
}

/**
 * Hook para obtener las reglas con su estado, su próxima ocurrencia y sus Vencidas
 */
export function useRecurringTransactions() {
  return useQuery({
    queryKey: recurringTransactionKeys.list(),
    queryFn: recurringTransactionService.getAll,
  });
}

/**
 * Hook para obtener el detalle de una regla
 */
export function useRecurringTransaction(id: number) {
  // El interceptor rechaza con ApiError: el 404 dice que la regla no existe
  return useQuery<RecurringTransactionDetailDTO, ApiError>({
    queryKey: recurringTransactionKeys.detail(id),
    queryFn: () => recurringTransactionService.getById(id),
    retry: retryUnlessNotFound,
  });
}

/**
 * Hook para obtener el historial de una regla en el período elegido
 */
export function useRecurringTransactionHistory(id: number, period: RecurringTransactionHistoryRequest) {
  return useQuery({
    queryKey: recurringTransactionKeys.history(id, period),
    queryFn: () => recurringTransactionService.getHistory(id, period),
    placeholderData: keepPreviousData,
  });
}

/**
 * Hook para obtener una ocurrencia guardada por regla + vencimiento; con null no pide nada.
 * No queda en caché al cerrar: el diálogo del pago tiene que abrir con los datos al día, no con
 * los viejos que después se reemplazan mientras se edita.
 */
export function useOccurrence(recurringTransactionId: number, dueDate: string | null) {
  return useQuery<OccurrenceItemDTO, ApiError>({
    queryKey: recurringTransactionKeys.occurrence(recurringTransactionId, dueDate),
    queryFn:
      dueDate === null
        ? skipToken
        : () => recurringTransactionService.getOccurrence(recurringTransactionId, dueDate),
    gcTime: 0,
    retry: retryUnlessNotFound,
  });
}

/**
 * Hook para obtener Próximos con los filtros elegidos
 */
export function useUpcomingOccurrences(filters: UpcomingOccurrencesRequest) {
  return useQuery({
    queryKey: recurringTransactionKeys.upcoming(filters),
    queryFn: () => recurringTransactionService.getUpcoming(filters),
    placeholderData: keepPreviousData,
  });
}

/**
 * Hook para obtener las próximas fechas de un patrón.
 * Recibe null mientras el patrón no es válido; el debounce lo aplica quien llama.
 */
export function useRecurrencePreview(pattern: RecurrencePreviewRequest | null) {
  return useQuery({
    queryKey: recurringTransactionKeys.preview(pattern),
    queryFn: () => recurringTransactionService.preview(pattern as RecurrencePreviewRequest),
    enabled: pattern !== null,
    placeholderData: keepPreviousData,
    staleTime: Infinity,
    retry: false,
  });
}

// ============================================================================
// Mutations
// ============================================================================

/**
 * Hook para crear una regla recurrente
 */
export function useCreateRecurringTransaction() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (data: RecurringTransactionCreateCommand) =>
      recurringTransactionService.create(data),
    onSuccess: (_response, data) => {
      // Con confirmación automática, si vence hoy ya se confirmó y creó su transacción
      if (data.autoConfirm) {
        invalidateAfterTransactionChange(queryClient);
        return;
      }
      queryClient.invalidateQueries({ queryKey: recurringTransactionKeys.all });
      queryClient.invalidateQueries({ queryKey: dashboardKeys.all });
      queryClient.invalidateQueries({ queryKey: reportKeys.all });
    },
  });
}

/**
 * Hook para editar una regla. Invalida siempre las cinco cachés: si hoy es vencimiento y no estaba
 * guardado, editar lo guarda en el momento, y con confirmación automática (vieja o nueva) crea su
 * transacción (C12).
 */
export function useUpdateRecurringTransaction() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, data }: { id: number; data: RecurringTransactionUpdateCommand }) =>
      recurringTransactionService.update(id, data),
    onSuccess: () => {
      invalidateAfterTransactionChange(queryClient);
    },
  });
}

/**
 * Hook para eliminar una regla. Invalida siempre las cinco cachés: sus pagos pasan a ser
 * transacciones manuales o se eliminan, y en los dos casos cambian Transacciones, el dashboard y
 * Reportes.
 * El detalle y el historial de la regla eliminada se marcan viejos sin pedirse de nuevo: la regla
 * ya no existe y el pedido avisaría "Recurso no encontrado" mientras se cierra la pantalla.
 */
export function useDeleteRecurringTransaction() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, deleteTransactions }: { id: number; deleteTransactions: boolean }) =>
      recurringTransactionService.remove(id, deleteTransactions),
    onSuccess: (_, { id }) => {
      const deletedRuleKeys = [
        recurringTransactionKeys.detail(id),
        [...recurringTransactionKeys.histories(), id],
      ];
      const isDeletedRuleQuery = (queryKey: readonly unknown[]) =>
        deletedRuleKeys.some((prefix) => prefix.every((part, index) => queryKey[index] === part));

      queryClient.invalidateQueries({
        queryKey: recurringTransactionKeys.all,
        predicate: (query) => isDeletedRuleQuery(query.queryKey),
        refetchType: "none",
      });
      queryClient.invalidateQueries({
        queryKey: recurringTransactionKeys.all,
        predicate: (query) => !isDeletedRuleQuery(query.queryKey),
      });
      queryClient.invalidateQueries({ queryKey: transactionKeys.all });
      queryClient.invalidateQueries({ queryKey: accountKeys.all });
      queryClient.invalidateQueries({ queryKey: dashboardKeys.all });
      queryClient.invalidateQueries({ queryKey: reportKeys.all });
    },
  });
}

/**
 * Hook para cancelar una regla. Invalida siempre las cinco cachés: antes de cancelar se guarda el
 * vencimiento de hoy si faltaba, y con confirmación automática crea su transacción.
 */
export function useCancelRecurringTransaction() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: number) => recurringTransactionService.cancel(id),
    onSuccess: () => {
      invalidateAfterTransactionChange(queryClient);
    },
  });
}

/**
 * Hook para confirmar una ocurrencia. Crea una transacción: cambian saldos, Transacciones, el
 * dashboard y Reportes.
 */
export function useConfirmOccurrence() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      recurringTransactionId,
      dueDate,
      data,
    }: {
      recurringTransactionId: number;
      dueDate: string;
      data: OccurrencePaymentCommand;
    }) => recurringTransactionService.confirmOccurrence(recurringTransactionId, dueDate, data),
    onSuccess: () => {
      invalidateAfterTransactionChange(queryClient);
    },
  });
}

/**
 * Hook para editar la transacción de una Confirmada. Cambia el pago: cambian saldos, Transacciones,
 * el dashboard y Reportes.
 */
export function useUpdateOccurrenceTransaction() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      recurringTransactionId,
      dueDate,
      data,
    }: {
      recurringTransactionId: number;
      dueDate: string;
      data: OccurrencePaymentCommand;
    }) =>
      recurringTransactionService.updateOccurrenceTransaction(recurringTransactionId, dueDate, data),
    onSuccess: () => {
      invalidateAfterTransactionChange(queryClient);
    },
  });
}

/**
 * Hook para omitir una ocurrencia. Si estaba Confirmada, borra su transacción. Invalida también
 * saldos y Transacciones siempre: la lista que vio el usuario puede estar desactualizada (por
 * ejemplo, si se confirmó automáticamente después de cargarla).
 */
export function useSkipOccurrence() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      recurringTransactionId,
      dueDate,
    }: {
      recurringTransactionId: number;
      dueDate: string;
    }) => recurringTransactionService.skipOccurrence(recurringTransactionId, dueDate),
    onSuccess: () => {
      invalidateAfterTransactionChange(queryClient);
    },
  });
}

/**
 * Hook para omitir todas las vencidas de una regla. Solo pasa Pendientes a Omitidas: no hay
 * transacciones ni saldos que cambien.
 */
export function useSkipOverdueOccurrences() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (recurringTransactionId: number) =>
      recurringTransactionService.skipOverdue(recurringTransactionId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: recurringTransactionKeys.all });
      queryClient.invalidateQueries({ queryKey: dashboardKeys.all });
      queryClient.invalidateQueries({ queryKey: reportKeys.all });
    },
  });
}

/**
 * Deshacer una Confirmada u Omitida. Invalida siempre las cinco cachés: deshacer una Confirmada
 * borra su transacción y cambia saldos.
 */
export function useUndoOccurrence() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      recurringTransactionId,
      dueDate,
    }: {
      recurringTransactionId: number;
      dueDate: string;
    }) => recurringTransactionService.undoOccurrence(recurringTransactionId, dueDate),
    onSuccess: () => {
      invalidateAfterTransactionChange(queryClient);
    },
  });
}
