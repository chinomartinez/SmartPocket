/**
 * Recurrence Preview
 * Muestra el primer vencimiento y los siguientes, calculados por el backend para el patrón del
 * formulario. No muestra errores: cada error va debajo de su campo (H34).
 */

import { useEffect, useMemo } from "react";
import { useRecurrencePreview } from "@/api/services/recurring-transactions/useRecurringTransactions";
import type { RecurrencePatternRequest } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import type { ApiError } from "@/api/types";
import { useDebouncedValue } from "@/hooks/useDebouncedValue";
import { formatDateOnlyLabel } from "@/utils/dateHelpers";

const PREVIEW_DEBOUNCE_MS = 400;

const DATE_FORMAT: Intl.DateTimeFormatOptions = {
  weekday: "long",
  day: "numeric",
  month: "long",
  year: "numeric",
};

interface RecurrencePreviewProps {
  /** Patrón válido del formulario, o null si todavía no es válido */
  pattern: RecurrencePatternRequest | null;
  /** Recibe el error del cálculo (o null) para mostrarlo debajo de cada campo */
  onErrorChange: (error: ApiError | null) => void;
}

export function RecurrencePreview({ pattern, onErrorChange }: RecurrencePreviewProps) {
  // Se debouncea la serialización para no depender de la identidad del objeto
  const patternKey = pattern ? JSON.stringify(pattern) : null;
  const debouncedKey = useDebouncedValue(patternKey, PREVIEW_DEBOUNCE_MS);
  const debouncedPattern = useMemo(
    () => (debouncedKey ? (JSON.parse(debouncedKey) as RecurrencePatternRequest) : null),
    [debouncedKey],
  );

  const { data: dueDates, isFetching, error } = useRecurrencePreview(debouncedPattern);
  const apiError = debouncedPattern ? (error as ApiError | null) : null;

  useEffect(() => {
    onErrorChange(apiError);
  }, [apiError, onErrorChange]);

  const renderContent = () => {
    if (!pattern || apiError) {
      return (
        <p className="text-xs text-text-quaternary">Completá el patrón para ver las fechas</p>
      );
    }

    if (!dueDates) {
      return <p className="text-xs text-text-quaternary">Calculando...</p>;
    }

    if (!dueDates.length) {
      return <p className="text-xs text-text-quaternary">El patrón no tiene próximas fechas.</p>;
    }

    const [firstDueDate, ...nextDueDates] = dueDates;

    return (
      <div className="space-y-2">
        <p className="text-sm font-semibold text-foreground">
          Primer vencimiento:{" "}
          <span className="font-normal">{formatDateOnlyLabel(firstDueDate, DATE_FORMAT)}</span>
        </p>
        {nextDueDates.length > 0 && (
          <ul className="space-y-1">
            {nextDueDates.map((dueDate) => (
              <li key={dueDate} className="text-xs text-muted-foreground first-letter:uppercase">
                {formatDateOnlyLabel(dueDate, DATE_FORMAT)}
              </li>
            ))}
          </ul>
        )}
      </div>
    );
  };

  return (
    <section
      aria-live="polite"
      className="rounded-lg border border-border-subtle bg-muted/20 p-3"
    >
      <div className="mb-2 flex items-center justify-between">
        <h3 className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">
          Próximas fechas
        </h3>
        {isFetching && <span className="text-[11px] text-text-quaternary">Actualizando...</span>}
      </div>
      {renderContent()}
    </section>
  );
}
