/**
 * Custom Hooks para Gestión de Transacciones
 * Hooks con TanStack Query para operaciones CRUD de transacciones
 */

import { skipToken, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { retryUnlessNotFound } from "@/api/queryRetry";
import { accountKeys } from "@/api/services/accounts/useAccounts";
import { dashboardKeys } from "@/api/services/dashboard/useDashboard";
import { reportKeys } from "@/api/services/reports/useReports";
import { transactionService } from "@/api/services/transactions/transactionService";
import type {
  ManualTransactionCreateCommand,
  ManualTransactionGetByIdDTO,
  TransactionListRequest,
} from "@/api/services/transactions/transactionTypes";
import type { ApiError } from "@/api/types";

// ============================================================================
// Query Keys
// ============================================================================

export const transactionKeys = {
  all: ["transactions"] as const,
  lists: () => [...transactionKeys.all, "list"] as const,
  list: (filters: TransactionListRequest) => [...transactionKeys.lists(), filters] as const,
  manualDetails: () => [...transactionKeys.all, "manual-detail"] as const,
  manualDetail: (id: number | null) => [...transactionKeys.manualDetails(), id] as const,
};

// ============================================================================
// Queries
// ============================================================================

/**
 * Hook para obtener una transacción manual por ID; con null no pide nada.
 * No queda en caché al cerrar el diálogo: tiene que abrir con los datos al día, no con los de una
 * transacción que se cambió o se eliminó.
 */
export function useManualTransaction(id: number | null) {
  return useQuery<ManualTransactionGetByIdDTO, ApiError>({
    queryKey: transactionKeys.manualDetail(id),
    queryFn: id === null ? skipToken : () => transactionService.getManualById(id),
    gcTime: 0,
    retry: retryUnlessNotFound,
  });
}

/**
 * Hook para obtener listado de transacciones con filtros
 * @param filters Filtros para el listado (cuenta, tipo, fechas, búsqueda)
 * @returns Query con lista de transacciones filtradas
 */
export function useTransactionList(filters: TransactionListRequest) {
  return useQuery({
    queryKey: transactionKeys.list(filters),
    queryFn: () => transactionService.getList(filters),
  });
}

// ============================================================================
// Mutations
// ============================================================================

/**
 * Hook para crear una transacción manual
 * @returns Mutation para crear la transacción manual
 */
export function useCreateManualTransaction() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: transactionService.createManual,
    onSuccess: () => {
      // Invalidar todas las queries de transacciones (lista y detalle)
      queryClient.invalidateQueries({ queryKey: transactionKeys.all });
      // También invalidar accountKeys para actualizar balances
      queryClient.invalidateQueries({ queryKey: accountKeys.all });
      // Invalidar el dashboard y Reportes para actualizar métricas, recientes y totales
      queryClient.invalidateQueries({ queryKey: dashboardKeys.all });
      queryClient.invalidateQueries({ queryKey: reportKeys.all });
    },
  });
}

/**
 * Hook para actualizar una transacción manual
 * @returns Mutation para actualizar la transacción manual
 */
export function useUpdateManualTransaction() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, data }: { id: number; data: ManualTransactionCreateCommand }) =>
      transactionService.updateManual(id, data),
    onSuccess: (_, variables) => {
      // Invalidar lista de transacciones
      queryClient.invalidateQueries({ queryKey: transactionKeys.all });
      // Invalidar detalle de la transacción actualizada
      queryClient.invalidateQueries({
        queryKey: transactionKeys.manualDetail(variables.id),
      });
      // También invalidar accountKeys para actualizar balances
      queryClient.invalidateQueries({ queryKey: accountKeys.all });
      // Invalidar el dashboard y Reportes para actualizar métricas, recientes y totales
      queryClient.invalidateQueries({ queryKey: dashboardKeys.all });
      queryClient.invalidateQueries({ queryKey: reportKeys.all });
    },
  });
}

/**
 * Hook para eliminar una transacción manual
 * @returns Mutation para eliminar la transacción manual
 */
export function useDeleteManualTransaction() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: transactionService.deleteManual,
    onSuccess: () => {
      // Solo las listas: el diálogo todavía está abierto, y volver a pedir el detalle de la
      // transacción eliminada daría 404. El detalle sale de la caché al cerrarlo
      queryClient.invalidateQueries({ queryKey: transactionKeys.lists() });

      // Invalidar accountKeys para recalcular balances
      queryClient.invalidateQueries({ queryKey: accountKeys.all });

      // Invalidar el dashboard y Reportes para actualizar métricas, recientes y totales
      queryClient.invalidateQueries({ queryKey: dashboardKeys.all });
      queryClient.invalidateQueries({ queryKey: reportKeys.all });
    },
  });
}
