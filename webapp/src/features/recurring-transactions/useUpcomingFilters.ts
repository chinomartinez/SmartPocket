/**
 * Estado de los filtros de Próximos y el request derivado para la API.
 */

import { useMemo, useState } from "react";
import { useDebouncedValue } from "@/hooks/useDebouncedValue";
import { useToday } from "@/hooks/useToday";
import { todayDateOnly } from "@/utils/dateHelpers";
import type { UpcomingOccurrencesRequest } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { DEFAULT_UPCOMING_PERIOD, getUpcomingUntil, type UpcomingPeriod } from "./upcomingPeriod";

const SEARCH_DEBOUNCE_MS = 300;

export interface UpcomingFiltersState {
  period: UpcomingPeriod;
  /** Fecha "hasta" de "Personalizado" */
  customTo: string | null;
  /** null: ingresos y gastos */
  isIncome: boolean | null;
  accountId: number | null;
  categoryId: number | null;
  search: string;
}

export interface UpcomingFilterHandlers {
  setPeriod: (period: UpcomingPeriod) => void;
  setCustomTo: (customTo: string) => void;
  /** Cambiar el tipo borra la categoría elegida: puede ser de otro tipo */
  setIsIncome: (isIncome: boolean | null) => void;
  setAccountId: (accountId: number | null) => void;
  setCategoryId: (categoryId: number | null) => void;
  setSearch: (search: string) => void;
}

export function useUpcomingFilters() {
  const [filters, setFilters] = useState<UpcomingFiltersState>({
    period: DEFAULT_UPCOMING_PERIOD,
    customTo: null,
    isIncome: null,
    accountId: null,
    categoryId: null,
    search: "",
  });

  const handlers: UpcomingFilterHandlers = {
    setPeriod: (period) =>
      setFilters((prev) => ({
        ...prev,
        period,
        // "Personalizado" arranca con el último día del período que estaba elegido
        customTo:
          period === "custom"
            ? (prev.customTo ?? getUpcomingUntil(prev.period, todayDateOnly(), null))
            : prev.customTo,
      })),
    setCustomTo: (customTo) => setFilters((prev) => ({ ...prev, customTo })),
    setIsIncome: (isIncome) =>
      setFilters((prev) => ({
        ...prev,
        isIncome,
        categoryId: isIncome === prev.isIncome ? prev.categoryId : null,
      })),
    setAccountId: (accountId) => setFilters((prev) => ({ ...prev, accountId })),
    setCategoryId: (categoryId) => setFilters((prev) => ({ ...prev, categoryId })),
    setSearch: (search) => setFilters((prev) => ({ ...prev, search })),
  };

  const debouncedSearch = useDebouncedValue(filters.search, SEARCH_DEBOUNCE_MS);
  const today = useToday();

  const request = useMemo<UpcomingOccurrencesRequest>(
    () => ({
      to: getUpcomingUntil(filters.period, today, filters.customTo),
      isIncome: filters.isIncome,
      accountId: filters.accountId,
      categoryId: filters.categoryId,
      search: debouncedSearch.trim(),
    }),
    [
      filters.period,
      filters.customTo,
      filters.isIncome,
      filters.accountId,
      filters.categoryId,
      debouncedSearch,
      today,
    ],
  );

  return { filters, handlers, request, today };
}
