/**
 * Pestaña Reglas: todas las reglas con su estado, con filtros de estado, tipo, cuenta, categoría y
 * búsqueda. La descripción lleva al detalle de la regla y cada regla se puede editar. Cancelar y
 * eliminar llegan con sus tickets.
 */

import { useMemo, useState } from "react";
import { useAccounts } from "@/api/services/accounts/useAccounts";
import { useCategories } from "@/api/services/categories/useCategories";
import { useRecurringTransactions } from "@/api/services/recurring-transactions/useRecurringTransactions";
import { useToday } from "@/hooks/useToday";
import { filterRules } from "./ruleFilters";
import { RuleFilterPanel } from "./RuleFilterPanel";
import { RuleEditModal } from "./RuleEditModal";
import { RuleList } from "./RuleList";
import { useRuleFilters } from "./useRuleFilters";

export function RulesTab() {
  const { filters, handlers } = useRuleFilters();
  const today = useToday();

  const { data: accounts = [] } = useAccounts();
  const { data: expenseCategories = [] } = useCategories(false);
  const { data: incomeCategories = [] } = useCategories(true);

  const { data: rules = [], isLoading, error } = useRecurringTransactions();
  const visibleRules = useMemo(() => filterRules(rules, filters), [rules, filters]);

  const [editingRuleId, setEditingRuleId] = useState<number>();

  return (
    <>
      <RuleFilterPanel
        filters={filters}
        handlers={handlers}
        accounts={accounts}
        categories={[...expenseCategories, ...incomeCategories]}
      />
      <RuleList
        rules={visibleRules}
        hasRules={rules.length > 0}
        today={today}
        isLoading={isLoading}
        error={error}
        onClearFilters={handlers.clear}
        onEdit={(rule) => setEditingRuleId(rule.id)}
      />
      {editingRuleId !== undefined && (
        <RuleEditModal ruleId={editingRuleId} onClose={() => setEditingRuleId(undefined)} />
      )}
    </>
  );
}
