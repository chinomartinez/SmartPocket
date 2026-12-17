/**
 * Filtros de la pestaña Reglas. Se aplican en la pantalla: el listado trae todas las reglas.
 */

import type {
  RecurringTransactionGetDTO,
  RecurringTransactionStatus,
} from "@/api/services/recurring-transactions/recurringTransactionTypes";

export interface RuleFilters {
  /** null: todos los estados */
  status: RecurringTransactionStatus | null;
  /** null: ingresos y gastos */
  isIncome: boolean | null;
  accountId: number | null;
  categoryId: number | null;
  /** Texto a buscar en la descripción, sin distinguir mayúsculas */
  search: string;
}

export const NO_RULE_FILTERS: RuleFilters = {
  status: null,
  isIncome: null,
  accountId: null,
  categoryId: null,
  search: "",
};

/**
 * Devuelve las reglas que cumplen todos los filtros, en el mismo orden.
 */
export function filterRules(
  rules: RecurringTransactionGetDTO[],
  filters: RuleFilters,
): RecurringTransactionGetDTO[] {
  const search = filters.search.trim().toLocaleLowerCase();

  return rules.filter(
    (rule) =>
      (filters.status === null || rule.status === filters.status) &&
      (filters.isIncome === null || rule.isIncome === filters.isIncome) &&
      (filters.accountId === null || rule.account.id === filters.accountId) &&
      (filters.categoryId === null || rule.category.id === filters.categoryId) &&
      (search === "" || rule.description.toLocaleLowerCase().includes(search)),
  );
}
