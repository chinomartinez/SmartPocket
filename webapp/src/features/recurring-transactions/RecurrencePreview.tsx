/**
 * Recurrence Preview
 * Muestra las próximas ocurrencias calculadas por el backend para el patrón del formulario
 */

import { useMemo } from "react";
import { useRecurrencePreview } from "@/api/services/recurring-transactions/useRecurringTransactions";
import type { RecurrencePatternRequest } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import type { ApiError } from "@/api/types";
import { useDebouncedValue } from "@/hooks/useDebouncedValue";
import { formatDateOnlyLabel } from "@/utils/dateHelpers";

const PREVIEW_DEBOUNCE_MS = 400;

interface RecurrencePreviewProps {
  /** Patrón válido del formulario, o null si todavía no es válido */
  pattern: RecurrencePatternRequest | null;
  /** Motivo por el que el patrón no es válido, para mostrarlo en lugar del preview */
  invalidReason?: string;
}

export function RecurrencePreview({ pattern, invalidReason }: RecurrencePreviewProps) {
  // Se debouncea la serialización para no depender de la identidad del objeto
  const patternKey = pattern ? JSON.stringify(pattern) : null;
  const debouncedKey = useDebouncedValue(patternKey, PREVIEW_DEBOUNCE_MS);
  const debouncedPattern = useMemo(
    () => (debouncedKey ? (JSON.parse(debouncedKey) as RecurrencePatternRequest) : null),
    [debouncedKey],
  );

  const { data: dueDates, isFetching, error } = useRecurrencePreview(debouncedPattern);
  const apiError = error as ApiError | null;

  const renderContent = () => {
    if (!pattern) {
      return (
        <p className="text-xs text-text-quaternary">
          {invalidReason ?? "Completá el patrón para ver las próximas fechas."}
        </p>
      );
    }

    if (apiError) {
      return (
        <p className="text-xs text-destructive">
          {apiError.errors?.[0]?.message ?? "No se pudieron calcular las próximas fechas."}
        </p>
      );
    }

    if (!dueDates) {
      return <p className="text-xs text-text-quaternary">Calculando...</p>;
    }

    if (!dueDates.length) {
      return (
        <p className="text-xs text-text-quaternary">El patrón no tiene próximas ocurrencias.</p>
      );
    }

    return (
      <ul className="space-y-1">
        {dueDates.map((dueDate) => (
          <li key={dueDate} className="text-sm text-foreground first-letter:uppercase">
            {formatDateOnlyLabel(dueDate, {
              weekday: "long",
              day: "numeric",
              month: "long",
              year: "numeric",
            })}
          </li>
        ))}
      </ul>
    );
  };

  return (
    <section
      aria-live="polite"
      className="rounded-lg border border-border-subtle bg-muted/20 p-3"
    >
      <div className="mb-2 flex items-center justify-between">
        <h3 className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">
          Próximas ocurrencias
        </h3>
        {isFetching && <span className="text-[11px] text-text-quaternary">Actualizando...</span>}
      </div>
      {renderContent()}
    </section>
  );
}
