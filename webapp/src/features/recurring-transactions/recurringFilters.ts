/**
 * Filtros que comparten Próximos y Reglas: tipo, cuenta, categoría y búsqueda.
 */

/** Valor de "Todas" en los selects de filtro */
export const ALL_FILTER_VALUE = "all";

export interface RecurringFilterValues {
  /** null: ingresos y gastos */
  isIncome: boolean | null;
  accountId: number | null;
  categoryId: number | null;
  search: string;
}

export interface RecurringFilterHandlers {
  /** Cambiar el tipo borra la categoría elegida: puede ser de otro tipo */
  setIsIncome: (isIncome: boolean | null) => void;
  setAccountId: (accountId: number | null) => void;
  setCategoryId: (categoryId: number | null) => void;
  setSearch: (search: string) => void;
}

/**
 * Handlers de los filtros compartidos, para el estado de filtros de cualquiera de las pestañas.
 */
export function createRecurringFilterHandlers<T extends RecurringFilterValues>(
  setFilters: (update: (prev: T) => T) => void,
): RecurringFilterHandlers {
  return {
    setIsIncome: (isIncome) => setFilters((prev) => withIsIncome(prev, isIncome)),
    setAccountId: (accountId) => setFilters((prev) => ({ ...prev, accountId })),
    setCategoryId: (categoryId) => setFilters((prev) => ({ ...prev, categoryId })),
    setSearch: (search) => setFilters((prev) => ({ ...prev, search })),
  };
}

/**
 * Cambia el tipo y borra la categoría elegida si el tipo cambió: puede ser de otro tipo.
 */
export function withIsIncome<T extends RecurringFilterValues>(filters: T, isIncome: boolean | null): T {
  return {
    ...filters,
    isIncome,
    categoryId: isIncome === filters.isIncome ? filters.categoryId : null,
  };
}
