/**
 * Período de Próximos: siempre empieza hoy; cada opción dice hasta cuándo llega.
 */

import { addDaysToDateOnly, daysBetweenDateOnly, isValidDateOnly } from "@/utils/dateHelpers";

export type UpcomingPeriod =
  | "today"
  | "next7"
  | "next30"
  | "next90"
  | "next180"
  | "next365"
  | "custom";

export const DEFAULT_UPCOMING_PERIOD: UpcomingPeriod = "next7";

export const UPCOMING_PERIOD_OPTIONS: { value: UpcomingPeriod; label: string }[] = [
  { value: "today", label: "Hoy" },
  { value: "next7", label: "Próximos 7 días" },
  { value: "next30", label: "Próximos 30 días" },
  { value: "next90", label: "Próximos 90 días" },
  { value: "next180", label: "Próximos 180 días" },
  { value: "next365", label: "Próximos 365 días" },
  { value: "custom", label: "Personalizado" },
];

const PERIOD_DAYS: Record<Exclude<UpcomingPeriod, "custom">, number> = {
  today: 1,
  next7: 7,
  next30: 30,
  next90: 90,
  next180: 180,
  next365: 365,
};

/**
 * Último día del período (incluido). Los días se cuentan incluyendo hoy:
 * "Próximos 7 días" con hoy 13/12 llega al 19/12.
 * En "Personalizado", una fecha inválida o anterior a hoy se toma como hoy.
 */
export function getUpcomingUntil(
  period: UpcomingPeriod,
  today: string,
  customTo: string | null,
): string {
  if (period === "custom") {
    return customTo && isValidDateOnly(customTo) && customTo >= today ? customTo : today;
  }

  return addDaysToDateOnly(today, PERIOD_DAYS[period] - 1);
}

/**
 * Días que faltan para el vencimiento: "Hoy", "Mañana" o "En N días".
 * Si ya pasó (una Vencida): "Ayer" o "Hace N días".
 */
export function formatDaysUntil(dueDate: string, today: string): string {
  const days = daysBetweenDateOnly(today, dueDate);

  if (Number.isNaN(days)) return "";
  if (days === 0) return "Hoy";
  if (days === 1) return "Mañana";
  if (days === -1) return "Ayer";
  if (days < 0) return `Hace ${-days} días`;
  return `En ${days} días`;
}
