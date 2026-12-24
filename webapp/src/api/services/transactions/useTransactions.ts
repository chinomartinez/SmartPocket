/**
 * Custom Hooks para Gestión de Transacciones
 * Hooks con TanStack Query para operaciones CRUD de transacciones
 */

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { transactionService } from "@/api/services/transactions/transactionService";
import type {
  ManualTransactionCreateCommand,
  TransactionListRequest,
} from "@/api/services/transactions/transactionTypes";
import { dashboardKeys } from "../dashboard/useDashboard";
import { accountKeys } from "../accounts/useAccounts";

// ============================================================================
// Query Keys
// ============================================================================

export const transactionKeys = {
  all: ["transactions"] as const,
  lists: () => [...transactionKeys.all, "list"] as const,
  list: (filters: TransactionListRequest) => [...transactionKeys.lists(), filters] as const,
  manualDetails: () => [...transactionKeys.all, "manual-detail"] as const,
  manualDetail: (id: number) => [...transactionKeys.manualDetails(), id] as const,
};

// ============================================================================
// Queries
// ============================================================================

/**
 * Hook para obtener una transacción manual por ID
 * @param id ID de la transacción
 * @param options Opciones adicionales para useQuery
 * @returns Query con datos de transacción
 */
export function useManualTransaction(id: number, options?: { enabled?: boolean }) {
  return useQuery({
    queryKey: transactionKeys.manualDetail(id),
    queryFn: () => transactionService.getManualById(id),
    enabled: options?.enabled !== undefined ? options.enabled : !!id,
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
      // Invalidar dashboard queries para actualizar métricas y recientes
      queryClient.invalidateQueries({ queryKey: dashboardKeys.all });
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
      // Invalidar dashboard queries para actualizar métricas y recientes
      queryClient.invalidateQueries({ queryKey: dashboardKeys.all });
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
    onSuccess: (_, deletedId) => {
      // Primero remover la query del detalle eliminado para evitar refetch 404
      queryClient.removeQueries({ queryKey: transactionKeys.manualDetail(deletedId) });

      // Luego invalidar las listas para refrescarlas
      queryClient.invalidateQueries({ queryKey: transactionKeys.lists() });

      // Invalidar accountKeys para recalcular balances
      queryClient.invalidateQueries({ queryKey: accountKeys.all });

      // Invalidar dashboard queries para actualizar métricas y recientes
      queryClient.invalidateQueries({ queryKey: dashboardKeys.all });
    },
  });
}
