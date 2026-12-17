/**
 * Recurrence Preview
 * Muestra el primer vencimiento y los siguientes, calculados por el backend para el patrón del
 * formulario. Al editar, también dónde termina la regla con los datos nuevos. No muestra errores:
 * cada error va debajo de su campo (H34).
 */

import { useEffect, useMemo } from "react";
import { useRecurrencePreview } from "@/api/services/recurring-transactions/useRecurringTransactions";
import type { RecurrencePreviewRequest } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import type { ApiError } from "@/api/types";
import { useDebouncedValue } from "@/hooks/useDebouncedValue";
import { formatDateOnlyLabel } from "@/utils/dateHelpers";
import { describePreviewEnd } from "./recurrencePattern";

const PREVIEW_DEBOUNCE_MS = 400;

const DATE_FORMAT: Intl.DateTimeFormatOptions = {
  weekday: "long",
  day: "numeric",
  month: "long",
  year: "numeric",
};

interface RecurrencePreviewProps {
  /** Patrón válido del formulario (con la regla, al editar), o null si todavía no es válido */
  pattern: RecurrencePreviewRequest | null;
  /** Recibe el error del cálculo (o null) para mostrarlo debajo de cada campo */
  onErrorChange: (error: ApiError | null) => void;
}

export function RecurrencePreview({ pattern, onErrorChange }: RecurrencePreviewProps) {
  // Se debouncea la serialización para no depender de la identidad del objeto
  const patternKey = pattern ? JSON.stringify(pattern) : null;
  const debouncedKey = useDebouncedValue(patternKey, PREVIEW_DEBOUNCE_MS);
  const debouncedPattern = useMemo(
    () => (debouncedKey ? (JSON.parse(debouncedKey) as RecurrencePreviewRequest) : null),
    [debouncedKey],
  );

  const { data: preview, isFetching, error } = useRecurrencePreview(debouncedPattern);
  const isEditing = pattern?.recurringTransactionId !== undefined;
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

    if (!preview) {
      return <p className="text-xs text-text-quaternary">Calculando...</p>;
    }

    // Al editar, dónde termina la regla con los datos nuevos (la última fecha y cuántas quedan)
    const end = isEditing ? describePreviewEnd(preview) : null;
    const endText = end && <p className="text-xs font-medium text-foreground">{end}</p>;

    if (!preview.dueDates.length) {
      return (
        endText ?? (
          <p className="text-xs text-text-quaternary">El patrón no tiene próximas fechas.</p>
        )
      );
    }

    const [firstDueDate, ...nextDueDates] = preview.dueDates;

    return (
      <div className="space-y-2">
        <p className="text-sm font-semibold text-foreground">
          {isEditing ? "Próximo vencimiento" : "Primer vencimiento"}:{" "}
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
        {endText}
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
