import { useQuery } from "@tanstack/react-query";
import { dashboardService } from "@/api/services/dashboard/dashboardService";

// Query key factory
export const dashboardKeys = {
  all: ["dashboard"] as const,
  balances: (accountId?: number) => [...dashboardKeys.all, "balances", accountId] as const,
  metrics: (accountId?: number) => [...dashboardKeys.all, "metrics", accountId] as const,
  upcomingRules: (accountId?: number) =>
    [...dashboardKeys.all, "upcoming-rules", accountId] as const,
};

export function useDashboardBalances(accountId?: number) {
  return useQuery({
    queryKey: dashboardKeys.balances(accountId),
    queryFn: () => dashboardService.getAccountBalances(accountId!),
    enabled: !!accountId,
    staleTime: 30000, // 30s
  });
}

export function useDashboardMetrics(accountId?: number) {
  return useQuery({
    queryKey: dashboardKeys.metrics(accountId),
    queryFn: () => dashboardService.getMonthlyMetrics(accountId!),
    enabled: !!accountId,
    staleTime: 30000, // 30s
  });
}

/**
 * Hook para el widget de próximos: hasta 5 reglas Activas de la cuenta con lo de hoy o lo próximo
 */
export function useDashboardUpcomingRules(accountId?: number) {
  return useQuery({
    queryKey: dashboardKeys.upcomingRules(accountId),
    queryFn: () => dashboardService.getUpcomingRules(accountId!),
    enabled: !!accountId,
  });
}
