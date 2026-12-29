/**
 * Custom Hook para gestión de filtros de transacciones
 * Maneja estado híbrido: localStorage para persistencia + URL para búsqueda/orden
 */

import { useState, useEffect, useMemo } from "react";
import { useLocation, useNavigationType, useSearchParams } from "react-router-dom";
import {
  getCurrentMonthToDateRange,
  getPeriodRange,
  type DateRange,
} from "@/utils/dateHelpers";
import type { TransactionListRequest } from "@/api/services/transactions/transactionTypes";
import {
  DEFAULT_TEMPORARY_FILTERS,
  readTemporaryFilters,
  writeTemporaryFilters,
  type OrderBy,
  type TemporaryFilters,
} from "./transactionFilterParams";

// ============================================================================
// Types
// ============================================================================

export type PeriodType = "today" | "week" | "month" | "year" | "custom";

/**
 * Filtros persistentes (localStorage)
 */
interface PersistedFilters {
  accountId: number;
  isIncome: boolean;
  period: PeriodType;
  customRange?: DateRange;
}

/**
 * Todos los filtros combinados
 */
export interface TransactionFilters extends PersistedFilters, TemporaryFilters {}

/**
 * Handlers para actualizar filtros
 */
export interface FilterHandlers {
  setAccountId: (accountId: number) => void;
  setIsIncome: (isIncome: boolean) => void;
  setPeriod: (period: PeriodType) => void;
  setCustomRange: (range: DateRange) => void;
  setSearch: (search: string) => void;
  setOrderBy: (orderBy: OrderBy) => void;
  resetFilters: () => void;
}

// ============================================================================
// Constants
// ============================================================================

const STORAGE_KEY = "transaction-filters";

// ============================================================================
// Hook
// ============================================================================

/**
 * Hook para gestionar filtros de transacciones con persistencia híbrida
 * @param defaultAccountId ID de cuenta por defecto (primera cuenta)
 * @returns Filtros, handlers, y request preparado para API
 */
export function useTransactionFilters(defaultAccountId: number = 0) {
  // ========================================================================
  // Estado persistente (localStorage)
  // ========================================================================

  const [persistedFilters, setPersistedFilters] = useState<PersistedFilters>(() => {
    const stored = localStorage.getItem(STORAGE_KEY);
    if (stored) {
      try {
        return JSON.parse(stored);
      } catch (error) {
        console.error("Error parsing stored filters:", error);
      }
    }

    // Valores por defecto
    return {
      accountId: defaultAccountId,
      isIncome: false, // Gastos por defecto
      period: "month",
      customRange: getCurrentMonthToDateRange(),
    };
  });

  // Guardar en localStorage cuando cambian filtros persistentes
  useEffect(() => {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(persistedFilters));
  }, [persistedFilters]);

  // Actualizar accountId cuando cambia defaultAccountId (primera carga)
  useEffect(() => {
    if (defaultAccountId !== 0 && persistedFilters.accountId === 0) {
      setPersistedFilters((prev) => ({ ...prev, accountId: defaultAccountId }));
    }
  }, [defaultAccountId, persistedFilters.accountId]);

  // ========================================================================
  // Estado temporal (URL)
  // ========================================================================

  // El valor de los campos sale del estado, que es inmediato; la URL es la copia que se recupera al
  // volver atrás. Se reemplaza la entrada del historial para no sumar una por cada letra
  const [searchParams, setSearchParams] = useSearchParams();
  const [temporaryFilters, setTemporaryFilters] = useState(() =>
    readTemporaryFilters(searchParams),
  );

  // Si la URL cambia por una navegación (el menú, o volver atrás dentro de la página), manda la URL.
  // Los cambios de los campos reemplazan la entrada y no pasan por acá
  const { key: locationKey } = useLocation();
  const navigationType = useNavigationType();
  const [syncedLocationKey, setSyncedLocationKey] = useState(locationKey);

  if (locationKey !== syncedLocationKey) {
    setSyncedLocationKey(locationKey);
    if (navigationType !== "REPLACE") setTemporaryFilters(readTemporaryFilters(searchParams));
  }

  const updateTemporaryFilters = (changes: Partial<TemporaryFilters>) => {
    const next = { ...temporaryFilters, ...changes };
    setTemporaryFilters(next);
    setSearchParams((prev) => writeTemporaryFilters(prev, next), { replace: true });
  };

  // ========================================================================
  // Handlers
  // ========================================================================

  const handlers: FilterHandlers = {
    setAccountId: (accountId: number) => {
      setPersistedFilters((prev) => ({ ...prev, accountId }));
    },

    setIsIncome: (isIncome: boolean) => {
      setPersistedFilters((prev) => ({ ...prev, isIncome }));
    },

    setPeriod: (period: PeriodType) => {
      setPersistedFilters((prev) => ({
        ...prev,
        period,
        // El rango debe existir antes de que el request derivado use "custom".
        customRange:
          period === "custom" ? (prev.customRange ?? getCurrentMonthToDateRange()) : prev.customRange,
      }));
    },

    setCustomRange: (range: DateRange) => {
      setPersistedFilters((prev) => ({ ...prev, customRange: range }));
    },

    setSearch: (search: string) => {
      updateTemporaryFilters({ search });
    },

    setOrderBy: (orderBy: OrderBy) => {
      updateTemporaryFilters({ orderBy });
    },

    resetFilters: () => {
      setPersistedFilters({
        accountId: defaultAccountId,
        isIncome: false,
        period: "month",
        customRange: getCurrentMonthToDateRange(),
      });
      updateTemporaryFilters(DEFAULT_TEMPORARY_FILTERS);
    },
  };

  // ========================================================================
  // Filtros combinados
  // ========================================================================

  const filters: TransactionFilters = {
    ...persistedFilters,
    ...temporaryFilters,
  };

  // ========================================================================
  // Request derivado para API
  // ========================================================================

  const request = useMemo<TransactionListRequest>(() => {
    const dateRange = getPeriodRange(persistedFilters.period, persistedFilters.customRange);

    return {
      accountId: persistedFilters.accountId,
      isIncome: persistedFilters.isIncome,
      from: dateRange.from,
      to: dateRange.to,
      search: temporaryFilters.search || undefined, // Convertir string vacío a undefined
    };
  }, [persistedFilters, temporaryFilters.search]);

  // ========================================================================
  // Return
  // ========================================================================

  return {
    filters,
    handlers,
    request,
  };
}
