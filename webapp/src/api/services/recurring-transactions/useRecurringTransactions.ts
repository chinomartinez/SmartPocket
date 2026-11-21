/**
 * Recurring Transactions Hooks
 * Custom hooks para transacciones recurrentes con TanStack Query
 */

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { recurringTransactionService } from "@/api/services/recurring-transactions/recurringTransactionService";
import type { RecurringTransactionCreateCommand } from "@/api/services/recurring-transactions/recurringTransactionTypes";

// ============================================================================
// Query Keys
// ============================================================================

export const recurringTransactionKeys = {
  all: ["recurring-transactions"] as const,
  lists: () => [...recurringTransactionKeys.all, "list"] as const,
  list: () => [...recurringTransactionKeys.lists()] as const,
};

// ============================================================================
// Queries
// ============================================================================

/**
 * Hook para obtener las reglas con su próximo vencimiento
 */
export function useRecurringTransactions() {
  return useQuery({
    queryKey: recurringTransactionKeys.list(),
    queryFn: recurringTransactionService.getAll,
  });
}

// ============================================================================
// Mutations
// ============================================================================

/**
 * Hook para crear una regla mensual
 */
export function useCreateRecurringTransaction() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (data: RecurringTransactionCreateCommand) =>
      recurringTransactionService.create(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: recurringTransactionKeys.all });
    },
  });
}
