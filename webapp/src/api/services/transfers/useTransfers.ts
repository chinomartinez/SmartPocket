/**
 * Custom Hooks para Gestión de Transferencias
 * Hooks con TanStack Query para operaciones CRUD de transferencias
 */

import {
  type QueryClient,
  skipToken,
  useMutation,
  useQuery,
  useQueryClient,
} from "@tanstack/react-query";
import { retryUnlessNotFound } from "@/api/queryRetry";
import { accountKeys } from "@/api/services/accounts/useAccounts";
import { dashboardKeys } from "@/api/services/dashboard/useDashboard";
import { reportKeys } from "@/api/services/reports/useReports";
import { transactionKeys } from "@/api/services/transactions/useTransactions";
import { transferService } from "@/api/services/transfers/transferService";
import type {
  TransferCreateCommand,
  TransferGetByIdDTO,
  TransferListRequest,
} from "@/api/services/transfers/transferTypes";
import type { ApiError } from "@/api/types";

// ============================================================================
// Query Keys
// ============================================================================

export const transferKeys = {
  all: ["transfers"] as const,
  lists: () => [...transferKeys.all, "list"] as const,
  list: (filters: TransferListRequest) => [...transferKeys.lists(), filters] as const,
  details: () => [...transferKeys.all, "detail"] as const,
  detail: (id: number | null) => [...transferKeys.details(), id] as const,
};

// ============================================================================
// Queries
// ============================================================================

/**
 * Hook para obtener una transferencia por ID; con null no pide nada.
 * No queda en caché al cerrar el diálogo: tiene que abrir con los datos al día, no con los de una
 * transferencia que se cambió o se eliminó.
 */
export function useTransfer(id: number | null) {
  return useQuery<TransferGetByIdDTO, ApiError>({
    queryKey: transferKeys.detail(id),
    queryFn: id === null ? skipToken : () => transferService.getById(id),
    gcTime: 0,
    retry: retryUnlessNotFound,
  });
}

/**
 * Hook para obtener listado de transferencias con filtros de periodo
 * @param filters Filtros para el listado (periodo from/to)
 * @returns Query con lista de transferencias filtradas
 */
export function useTransferList(filters: TransferListRequest) {
  return useQuery({
    queryKey: transferKeys.list(filters),
    queryFn: () => transferService.getList(filters),
  });
}

// ============================================================================
// Mutations
// ============================================================================

/**
 * Lo que invalida una mutación de transferencias además de las transferencias: cada una tiene una
 * transacción en cada cuenta, así que cambian los saldos, Transacciones, el dashboard y Reportes.
 */
function invalidateTransactionData(queryClient: QueryClient) {
  queryClient.invalidateQueries({ queryKey: transactionKeys.all });
  queryClient.invalidateQueries({ queryKey: accountKeys.all });
  queryClient.invalidateQueries({ queryKey: dashboardKeys.all });
  queryClient.invalidateQueries({ queryKey: reportKeys.all });
}

/**
 * Hook para crear una nueva transferencia
 * @returns Mutation para crear transferencia
 */
export function useCreateTransfer() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: transferService.create,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: transferKeys.all });
      invalidateTransactionData(queryClient);
    },
  });
}

/**
 * Hook para actualizar una transferencia existente
 * @returns Mutation para actualizar transferencia
 */
export function useUpdateTransfer() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, data }: { id: number; data: TransferCreateCommand }) =>
      transferService.update(id, data),
    onSuccess: () => {
      // Incluye el detalle de la transferencia actualizada
      queryClient.invalidateQueries({ queryKey: transferKeys.all });
      invalidateTransactionData(queryClient);
    },
  });
}

/**
 * Hook para eliminar una transferencia
 * @returns Mutation para eliminar transferencia
 */
export function useDeleteTransfer() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: transferService.delete,
    onSuccess: () => {
      // Solo las listas: el diálogo todavía está abierto, y volver a pedir el detalle de la
      // transferencia eliminada daría 404. El detalle sale de la caché al cerrarlo
      queryClient.invalidateQueries({ queryKey: transferKeys.lists() });
      invalidateTransactionData(queryClient);
    },
  });
}
