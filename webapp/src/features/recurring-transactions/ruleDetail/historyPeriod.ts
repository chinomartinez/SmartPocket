/**
 * Período del historial del detalle de la regla: el mismo filtro que Transacciones, sin "Hoy",
 * porque el historial termina ayer (lo de hoy va en las próximas fechas, C11).
 */

import {
  compareDateOnly,
  getPeriodRange,
  isValidDateOnly,
  type DateRange,
} from "@/utils/dateHelpers";

export type HistoryPeriod = "week" | "month" | "year" | "custom";

export const DEFAULT_HISTORY_PERIOD: HistoryPeriod = "month";

export const HISTORY_PERIOD_OPTIONS: { value: HistoryPeriod; label: string }[] = [
  { value: "week", label: "Semana" },
  { value: "month", label: "Mes" },
  { value: "year", label: "Año" },
  { value: "custom", label: "Personalizado" },
];

/**
 * Rango del período, calculado igual que en Transacciones. En "Personalizado", un rango con alguna
 * fecha inválida se toma como el mes actual, y uno con las fechas al revés se da vuelta.
 */
export function getHistoryRange(period: HistoryPeriod, customRange: DateRange | null): DateRange {
  if (period !== "custom") return getPeriodRange(period);

  if (!customRange || !isValidDateOnly(customRange.from) || !isValidDateOnly(customRange.to)) {
    return getPeriodRange("month");
  }

  return compareDateOnly(customRange.from, customRange.to) <= 0
    ? customRange
    : { from: customRange.to, to: customRange.from };
}
