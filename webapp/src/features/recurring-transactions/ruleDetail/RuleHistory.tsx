/**
 * Historial de la regla: lo resuelto (Confirmadas y Omitidas) con fecha anterior a hoy, con el
 * mismo filtro de período que Transacciones, sin "Hoy" (lo de hoy va en las próximas fechas, C11).
 */

import { useRecurringTransactionHistory } from "@/api/services/recurring-transactions/useRecurringTransactions";
import type { OccurrenceItemDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import type { ApiError } from "@/api/types";
import { ErrorAlert } from "@/components/ErrorAlert";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { HISTORY_PERIOD_OPTIONS, type HistoryPeriod } from "./historyPeriod";
import { OccurrenceRows, type OccurrenceActionHandlers } from "../occurrences/OccurrenceRows";
import { useHistoryFilter } from "./useHistoryFilter";

interface RuleHistoryProps {
  ruleId: number;
  today: string;
  actions: OccurrenceActionHandlers;
}

export function RuleHistory({ ruleId, today, actions }: RuleHistoryProps) {
  const { period, customRange, range, setPeriod, setCustomRange } = useHistoryFilter();
  const { data: occurrences = [], isLoading, error } = useRecurringTransactionHistory(ruleId, range);

  return (
    <section aria-labelledby="history-title" className="space-y-3">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
        <h2 id="history-title" className="text-sm font-semibold text-foreground">
          Historial
        </h2>

        <div className="flex flex-col gap-2 sm:items-end">
          <Select value={period} onValueChange={(value) => setPeriod(value as HistoryPeriod)}>
            <SelectTrigger className="w-full sm:w-48" aria-label="Período del historial">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              {HISTORY_PERIOD_OPTIONS.map((option) => (
                <SelectItem key={option.value} value={option.value}>
                  {option.label}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>

          {period === "custom" && (
            <div className="flex items-center gap-2">
              <Input
                type="date"
                aria-label="Desde"
                className="flex-1 text-sm"
                value={customRange.from}
                onChange={(e) => setCustomRange({ ...customRange, from: e.target.value })}
              />
              <span className="text-sm text-text-quaternary">—</span>
              <Input
                type="date"
                aria-label="Hasta"
                className="flex-1 text-sm"
                value={customRange.to}
                onChange={(e) => setCustomRange({ ...customRange, to: e.target.value })}
              />
            </div>
          )}
        </div>
      </div>

      <HistoryList
        occurrences={occurrences}
        today={today}
        isLoading={isLoading}
        error={error}
        actions={actions}
      />
    </section>
  );
}

function HistoryList({
  occurrences,
  today,
  isLoading,
  error,
  actions,
}: {
  occurrences: OccurrenceItemDTO[];
  today: string;
  isLoading: boolean;
  error: ApiError | null;
  actions: OccurrenceActionHandlers;
}) {
  if (isLoading) {
    return <div className="glass-card h-20 animate-pulse rounded-xl" />;
  }

  if (error) {
    return <ErrorAlert error={error} />;
  }

  if (!occurrences.length) {
    return (
      <p className="glass-card rounded-xl p-6 text-center text-sm text-text-quaternary">
        No hay pagos ni omisiones en este período.
      </p>
    );
  }

  return <OccurrenceRows occurrences={occurrences} today={today} actions={actions} />;
}
