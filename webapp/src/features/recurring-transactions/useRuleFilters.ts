/**
 * Estado de los filtros de la pestaña Reglas.
 */

import { useState } from "react";
import type { RecurringTransactionStatus } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import type { RecurringFilterSetters } from "./RecurringFilterFields";
import { NO_RULE_FILTERS, type RuleFilters } from "./ruleFilters";

export interface RuleFilterHandlers extends RecurringFilterSetters {
  setStatus: (status: RecurringTransactionStatus | null) => void;
  /** Vuelve a mostrar todas las reglas */
  clear: () => void;
}

export function useRuleFilters() {
  const [filters, setFilters] = useState<RuleFilters>(NO_RULE_FILTERS);

  const handlers: RuleFilterHandlers = {
    setStatus: (status) => setFilters((prev) => ({ ...prev, status })),
    setIsIncome: (isIncome) =>
      setFilters((prev) => ({
        ...prev,
        isIncome,
        categoryId: isIncome === prev.isIncome ? prev.categoryId : null,
      })),
    setAccountId: (accountId) => setFilters((prev) => ({ ...prev, accountId })),
    setCategoryId: (categoryId) => setFilters((prev) => ({ ...prev, categoryId })),
    setSearch: (search) => setFilters((prev) => ({ ...prev, search })),
    clear: () => setFilters(NO_RULE_FILTERS),
  };

  return { filters, handlers };
}
