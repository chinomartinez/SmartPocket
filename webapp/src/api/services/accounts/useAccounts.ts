/**
 * Custom Hooks para Gestión de Cuentas
 * Hooks con TanStack Query para operaciones CRUD de cuentas
 */

import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { accountService } from "@/api/services/accounts/accountService";
import type { AccountCreateCommand } from "@/api/services/accounts/accountTypes";
import { dashboardKeys } from "@/api/services/dashboard/useDashboard";
import { reportKeys } from "@/api/services/reports/useReports";
import { transactionKeys } from "@/api/services/transactions/useTransactions";

// ============================================================================
// Query Keys
// ============================================================================

export const accountKeys = {
  all: ["accounts"] as const,
  detail: (id: number) => ["accounts", id] as const,
  usage: (id: number) => ["accounts", id, "usage"] as const,
};

// ============================================================================
// Queries
// ============================================================================

/**
 * Hook para obtener todas las cuentas
 * @returns Query con array de cuentas
 */
export function useAccounts() {
  return useQuery({
    queryKey: accountKeys.all,
    queryFn: accountService.getAll,
  });
}

/**
 * Hook para obtener una cuenta por ID
 * @param id - ID de la cuenta
 * @returns Query con datos de la cuenta
 */
export function useAccount(id: number) {
  return useQuery({
    queryKey: accountKeys.detail(id),
    queryFn: () => accountService.getById(id),
    enabled: !!id, // Solo ejecutar si hay ID válido
  });
}

/**
 * Hook para obtener lo que usa una cuenta, antes de eliminarla
 * @param id - ID de la cuenta
 * @param enabled - Solo se consulta mientras el diálogo de eliminar está abierto
 */
export function useAccountUsage(id: number, enabled: boolean) {
  return useQuery({
    queryKey: accountKeys.usage(id),
    queryFn: () => accountService.getUsage(id),
    enabled: enabled && !!id,
  });
}

// ============================================================================
// Mutations
// ============================================================================

/**
 * Hook para crear una nueva cuenta
 * @returns Mutation para crear cuenta
 */
export function useCreateAccount() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: accountService.create,
    onSuccess: () => {
      // Invalidar lista de cuentas para refrescar
      queryClient.invalidateQueries({ queryKey: accountKeys.all });
      // Invalidar el dashboard y Reportes para actualizar saldos y totales
      queryClient.invalidateQueries({ queryKey: dashboardKeys.all });
      queryClient.invalidateQueries({ queryKey: reportKeys.all });
    },
  });
}

/**
 * Hook para actualizar una cuenta existente
 * @returns Mutation para actualizar cuenta
 */
export function useUpdateAccount() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, data }: { id: number; data: AccountCreateCommand }) =>
      accountService.update(id, data),
    onSuccess: (_, variables) => {
      // Invalidar lista de cuentas
      queryClient.invalidateQueries({ queryKey: accountKeys.all });
      // Invalidar detalle de la cuenta actualizada
      queryClient.invalidateQueries({
        queryKey: accountKeys.detail(variables.id),
      });
      // Las filas de Transacciones muestran la cuenta, también la otra de una transferencia
      queryClient.invalidateQueries({ queryKey: transactionKeys.all });
      // Invalidar el dashboard y Reportes para actualizar saldos y totales
      queryClient.invalidateQueries({ queryKey: dashboardKeys.all });
      queryClient.invalidateQueries({ queryKey: reportKeys.all });
    },
  });
}

/**
 * Hook para eliminar una cuenta (soft delete)
 * @returns Mutation para eliminar cuenta
 */
export function useDeleteAccount() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: accountService.delete,
    onSuccess: () => {
      // Invalidar lista de cuentas para refrescar
      queryClient.invalidateQueries({ queryKey: accountKeys.all });
      // Invalidar el dashboard y Reportes para actualizar saldos y totales
      queryClient.invalidateQueries({ queryKey: dashboardKeys.all });
      queryClient.invalidateQueries({ queryKey: reportKeys.all });
    },
  });
}
