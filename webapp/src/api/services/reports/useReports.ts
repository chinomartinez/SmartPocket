/**
 * Custom Hooks de Reportes
 * Hooks con TanStack Query para las consultas de Reportes
 */

import { useQuery } from "@tanstack/react-query";
import { reportService } from "@/api/services/reports/reportService";
import type {
  ReportBreakdownGroupDTO,
  ReportBreakdownRequest,
  ReportEvolutionPeriodDTO,
  ReportEvolutionRequest,
  ReportGroupTransactionsRequest,
} from "@/api/services/reports/reportTypes";
import type { TransactionRowDTO } from "@/api/services/transactions/transactionTypes";
import type { ApiError } from "@/api/types";

// ============================================================================
// Query Keys
// ============================================================================

/**
 * Las invalida toda mutación que invalida el dashboard: los dos suman las mismas transacciones.
 * También editar una categoría, porque el desglose muestra su nombre y su ícono.
 */
export const reportKeys = {
  all: ["reports"] as const,
  evolutions: () => [...reportKeys.all, "evolution"] as const,
  evolution: (request: ReportEvolutionRequest) => [...reportKeys.evolutions(), request] as const,
  breakdowns: () => [...reportKeys.all, "breakdown"] as const,
  breakdown: (request: ReportBreakdownRequest) => [...reportKeys.breakdowns(), request] as const,
  groupTransactions: () => [...reportKeys.all, "groupTransactions"] as const,
  groupTransactionList: (request: ReportGroupTransactionsRequest) =>
    [...reportKeys.groupTransactions(), request] as const,
};

// ============================================================================
// Queries
// ============================================================================

/**
 * Por defecto, sin red una query queda en espera sin error, y la pantalla parecería estar cargando. Así
 * falla y se puede avisar; cuando vuelve la red se piden de nuevo.
 */
const FAIL_WHEN_OFFLINE = { networkMode: "always", refetchOnReconnect: true } as const;

/**
 * Hook para obtener los ingresos y gastos por mes o por año de las cuentas elegidas, de todas las
 * transacciones o de un grupo
 */
export function useReportEvolution(request: ReportEvolutionRequest) {
  return useQuery<ReportEvolutionPeriodDTO[], ApiError>({
    queryKey: reportKeys.evolution(request),
    queryFn: () => reportService.getEvolution(request),
    ...FAIL_WHEN_OFFLINE,
  });
}

/**
 * Hook para obtener los gastos o los ingresos de un período repartidos por categoría
 */
export function useReportBreakdown(request: ReportBreakdownRequest) {
  return useQuery<ReportBreakdownGroupDTO[], ApiError>({
    queryKey: reportKeys.breakdown(request),
    queryFn: () => reportService.getBreakdown(request),
    ...FAIL_WHEN_OFFLINE,
  });
}

/**
 * Hook para obtener las transacciones de un grupo del desglose en un período
 */
export function useReportGroupTransactions(request: ReportGroupTransactionsRequest) {
  return useQuery<TransactionRowDTO[], ApiError>({
    queryKey: reportKeys.groupTransactionList(request),
    queryFn: () => reportService.getGroupTransactions(request),
    ...FAIL_WHEN_OFFLINE,
  });
}
