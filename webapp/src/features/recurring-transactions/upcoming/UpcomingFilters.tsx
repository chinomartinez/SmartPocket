/**
 * Filtros de Próximos: período (siempre desde hoy), tipo, cuenta, categoría y búsqueda.
 */

import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import type { AccountGetDTO } from "@/api/services/accounts/accountTypes";
import type { CategoryGetDTO } from "@/api/services/categories/categoryTypes";
import { RecurringFilterFields } from "../shared/RecurringFilterFields";
import { UPCOMING_PERIOD_OPTIONS, type UpcomingPeriod } from "./upcomingPeriod";
import type { UpcomingFilterHandlers, UpcomingFiltersState } from "./useUpcomingFilters";

interface UpcomingFiltersProps {
  filters: UpcomingFiltersState;
  handlers: UpcomingFilterHandlers;
  today: string;
  accounts: AccountGetDTO[];
  categories: CategoryGetDTO[];
}

export function UpcomingFilters({
  filters,
  handlers,
  today,
  accounts,
  categories,
}: UpcomingFiltersProps) {
  return (
    <div className="glass-card mb-6 rounded-2xl border border-white/10 p-4 md:p-6">
      <div className="grid grid-cols-1 gap-4 md:grid-cols-2 lg:grid-cols-3">
        {/* Período */}
        <div className="space-y-2">
          <label className="text-sm font-medium text-text-tertiary">Período</label>
          <Select
            value={filters.period}
            onValueChange={(value) => handlers.setPeriod(value as UpcomingPeriod)}
          >
            <SelectTrigger className="w-full">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              {UPCOMING_PERIOD_OPTIONS.map((option) => (
                <SelectItem key={option.value} value={option.value}>
                  {option.label}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>

          {filters.period === "custom" && (
            <div className="flex items-center gap-2 pt-2">
              <span className="text-sm text-text-quaternary">Hasta</span>
              <Input
                type="date"
                className="flex-1 text-sm"
                min={today}
                value={filters.customTo ?? ""}
                onChange={(e) => handlers.setCustomTo(e.target.value)}
              />
            </div>
          )}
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
