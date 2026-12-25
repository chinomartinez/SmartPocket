/**
 * Estado de los filtros de la pestaña Reglas.
 */

import { useState } from "react";
import type { RecurringTransactionStatus } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { createRecurringFilterHandlers, type RecurringFilterHandlers } from "../shared/recurringFilters";
import { NO_RULE_FILTERS, type RuleFilters } from "./ruleFilters";

export interface RuleFilterHandlers extends RecurringFilterHandlers {
  setStatus: (status: RecurringTransactionStatus | null) => void;
  /** Vuelve a mostrar todas las reglas */
  clear: () => void;
}

export function useRuleFilters() {
  const [filters, setFilters] = useState<RuleFilters>(NO_RULE_FILTERS);

  const handlers: RuleFilterHandlers = {
    ...createRecurringFilterHandlers(setFilters),
    setStatus: (status) => setFilters((prev) => ({ ...prev, status })),
    clear: () => setFilters(NO_RULE_FILTERS),
  };

  return { filters, handlers };
}
