/**
 * Filtros de la pestaña Reglas: estado, tipo, cuenta, categoría y búsqueda.
 */

import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import type { AccountGetDTO } from "@/api/services/accounts/accountTypes";
import type { CategoryGetDTO } from "@/api/services/categories/categoryTypes";
import type { RecurringTransactionStatus } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { RecurringFilterFields } from "../shared/RecurringFilterFields";
import { ALL_FILTER_VALUE as ALL } from "../shared/recurringFilters";
import type { RuleFilters } from "./ruleFilters";
import { RULE_STATUS_OPTIONS } from "./ruleStatus";
import type { RuleFilterHandlers } from "./useRuleFilters";

interface RuleFilterPanelProps {
  filters: RuleFilters;
  handlers: RuleFilterHandlers;
  accounts: AccountGetDTO[];
  categories: CategoryGetDTO[];
}

export function RuleFilterPanel({ filters, handlers, accounts, categories }: RuleFilterPanelProps) {
  return (
    <div className="glass-card mb-6 rounded-2xl border border-white/10 p-4 md:p-6">
      <div className="grid grid-cols-1 gap-4 md:grid-cols-2 lg:grid-cols-3">
        {/* Estado */}
        <div className="space-y-2">
          <label className="text-sm font-medium text-text-tertiary">Estado</label>
          <Select
            value={filters.status ?? ALL}
            onValueChange={(value) =>
              handlers.setStatus(value === ALL ? null : (value as RecurringTransactionStatus))
            }
          >
            <SelectTrigger className="w-full">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              {RULE_STATUS_OPTIONS.map((option) => (
                <SelectItem key={option.label} value={option.value ?? ALL}>
                  {option.label}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>

        <RecurringFilterFields
          filters={filters}
          handlers={handlers}
          accounts={accounts}
          categories={categories}
        />
      </div>
    </div>
  );
}
