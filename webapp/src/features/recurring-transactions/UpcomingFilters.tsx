/**
 * Filtros de Próximos: período (siempre desde hoy), tipo, cuenta, categoría y búsqueda.
 */

import { Search } from "lucide-react";
import { IconBox } from "@/components/iconBoxes/IconBox";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { cn } from "@/utils/utils";
import type { AccountGetDTO } from "@/api/services/accounts/accountTypes";
import type { CategoryGetDTO } from "@/api/services/categories/categoryTypes";
import { UPCOMING_PERIOD_OPTIONS, type UpcomingPeriod } from "./upcomingPeriod";
import type { UpcomingFilterHandlers, UpcomingFiltersState } from "./useUpcomingFilters";

const ALL = "all";

const TYPE_OPTIONS: { value: boolean | null; label: string }[] = [
  { value: null, label: "Todos" },
  { value: false, label: "💸 Gastos" },
  { value: true, label: "💰 Ingresos" },
];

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
  const visibleCategories =
    filters.isIncome === null
      ? categories
      : categories.filter((category) => category.isIncome === filters.isIncome);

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

        {/* Tipo */}
        <div className="space-y-2">
          <label className="text-sm font-medium text-text-tertiary">Tipo</label>
          <div className="flex gap-2 rounded-xl bg-muted/50 p-1">
            {TYPE_OPTIONS.map((option) => (
              <button
                key={option.label}
                type="button"
                onClick={() => handlers.setIsIncome(option.value)}
                aria-pressed={filters.isIncome === option.value}
                className={cn(
                  "flex-1 whitespace-nowrap rounded-lg border px-2 py-1 text-sm font-semibold transition-all duration-200",
                  filters.isIncome === option.value
                    ? "border-sp-blue-500 bg-sp-blue-500/20 text-foreground"
                    : "border-border text-text-tertiary hover:bg-hover-muted",
                )}
              >
                {option.label}
              </button>
            ))}
          </div>
        </div>

        {/* Cuenta */}
        <div className="space-y-2">
          <label className="text-sm font-medium text-text-tertiary">Cuenta</label>
          <Select
            value={filters.accountId?.toString() ?? ALL}
            onValueChange={(value) => handlers.setAccountId(value === ALL ? null : Number(value))}
          >
            <SelectTrigger className="w-full">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value={ALL}>Todas las cuentas</SelectItem>
              {accounts.map((account) => (
                <SelectItem key={account.id} value={account.id.toString()}>
                  <div className="flex items-center gap-2">
                    <IconBox icon={account.icon} size="xs" shape="rounded" backgroundOpacity={20} />
                    <span>{account.name}</span>
                  </div>
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>

        {/* Categoría */}
        <div className="space-y-2">
          <label className="text-sm font-medium text-text-tertiary">Categoría</label>
          <Select
            value={filters.categoryId?.toString() ?? ALL}
            onValueChange={(value) => handlers.setCategoryId(value === ALL ? null : Number(value))}
          >
            <SelectTrigger className="w-full">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value={ALL}>Todas las categorías</SelectItem>
              {visibleCategories.map((category) => (
                <SelectItem key={category.id} value={category.id.toString()}>
                  <div className="flex items-center gap-2">
                    <IconBox icon={category.icon} size="xs" shape="rounded" backgroundOpacity={20} />
                    <span>{category.name}</span>
                  </div>
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>

        {/* Búsqueda */}
        <div className="space-y-2 md:col-span-2">
          <label className="text-sm font-medium text-text-tertiary">Buscar</label>
          <div className="relative">
            <Search className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-text-quaternary" />
            <Input
              type="text"
              placeholder="Buscar por descripción..."
              className="pl-10"
              value={filters.search}
              onChange={(e) => handlers.setSearch(e.target.value)}
            />
          </div>
        </div>
      </div>
    </div>
  );
}
