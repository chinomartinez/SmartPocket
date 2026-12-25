/**
 * Recurrence Pattern helpers
 * Funciones puras para el patrón de recurrencia del formulario y la lista.
 * El cálculo de fechas vive en el backend (preview); acá solo se valida y se describe.
 */

import type {
  RecurrenceFrequency,
  RecurrencePatternRequest,
  RecurrencePreviewResponse,
  WeekDay,
} from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { formatDateOnlyLabel } from "@/utils/dateHelpers";
import type { RecurrencePatternFormValues } from "./recurringTransactionSchema";

export interface WeekDayOption {
  value: WeekDay;
  short: string;
  label: string;
}

/**
 * Días de la semana de lunes a domingo, como la semana del calendario de recurrencia.
 */
export const WEEK_DAYS: readonly WeekDayOption[] = [
  { value: 1, short: "lun", label: "Lunes" },
  { value: 2, short: "mar", label: "Martes" },
  { value: 3, short: "mié", label: "Miércoles" },
  { value: 4, short: "jue", label: "Jueves" },
  { value: 5, short: "vie", label: "Viernes" },
  { value: 6, short: "sáb", label: "Sábado" },
  { value: 0, short: "dom", label: "Domingo" },
];

export const FREQUENCY_LABELS: Record<RecurrenceFrequency, string> = {
  Once: "Única vez",
  Daily: "Diaria",
  Weekly: "Semanal",
  Monthly: "Mensual",
  Yearly: "Anual",
};

const INTERVAL_UNITS: Record<Exclude<RecurrenceFrequency, "Once">, [string, string]> = {
  Daily: ["día", "días"],
  Weekly: ["semana", "semanas"],
  Monthly: ["mes", "meses"],
  Yearly: ["año", "años"],
};

/**
 * Unidad del intervalo en singular o plural ("semana" / "semanas").
 */
export function getIntervalUnit(frequency: RecurrenceFrequency, interval: number): string {
  if (frequency === "Once") return "";
  const [singular, plural] = INTERVAL_UNITS[frequency];
  return interval === 1 ? singular : plural;
}

function weekDayOrder(day: WeekDay): number {
  return (day + 6) % 7;
}

function uniqueSorted<T>(values: T[], order: (value: T) => number): T[] {
  return [...new Set(values)].sort((a, b) => order(a) - order(b));
}

/**
 * Convierte los valores del formulario en el patrón que espera la API:
 * solo envía los días de la frecuencia elegida y el fin seleccionado.
 */
export function toRecurrencePatternRequest(
  values: RecurrencePatternFormValues,
): RecurrencePatternRequest {
  const isOnce = values.frequency === "Once";

  return {
    frequency: values.frequency,
    interval: isOnce ? 1 : (values.interval ?? 1),
    daysOfWeek:
      values.frequency === "Weekly" ? uniqueSorted(values.daysOfWeek, weekDayOrder) : [],
    daysOfMonth:
      values.frequency === "Monthly" ? uniqueSorted(values.daysOfMonth, (day) => day) : [],
    startDate: values.startDate,
    endDate: !isOnce && values.endType === "date" ? values.endDate : null,
    occurrenceCount:
      !isOnce && values.endType === "count" ? (values.occurrenceCount ?? null) : null,
  };
}

/**
 * Une una lista en castellano: "1, 15 y 30".
 */
export function joinWithAnd(items: string[]): string {
  if (items.length <= 1) return items.join("");
  return `${items.slice(0, -1).join(", ")} y ${items[items.length - 1]}`;
}

/**
 * Cuándo vence, sin el fin: "Todos los meses el 16".
 */
export function describeFrequency(pattern: RecurrencePatternRequest): string {
  const { frequency, interval } = pattern;

  switch (frequency) {
    case "Once":
      return "Única vez";
    case "Daily":
      return interval === 1 ? "Todos los días" : `Cada ${interval} días`;
    case "Weekly": {
      const days = uniqueSorted(pattern.daysOfWeek, weekDayOrder)
        .map((day) => WEEK_DAYS.find((option) => option.value === day)?.short ?? "")
        .join(", ");
      const prefix = interval === 1 ? "Todas las semanas" : `Cada ${interval} semanas`;
      return `${prefix}: ${days}`;
    }
    case "Monthly": {
      const days = joinWithAnd(
        uniqueSorted(pattern.daysOfMonth, (day) => day).map(String),
      );
      const prefix = interval === 1 ? "Todos los meses" : `Cada ${interval} meses`;
      return `${prefix} el ${days}`;
    }
    case "Yearly": {
      const date = formatDateOnlyLabel(pattern.startDate, { day: "2-digit", month: "2-digit" });
      const prefix = interval === 1 ? "Todos los años" : `Cada ${interval} años`;
      return `${prefix} el ${date}`;
    }
  }
}

/**
 * Descripción legible del patrón: "Cada 2 semanas: lun, mié · 6 veces".
 */
export function describeRecurrence(pattern: RecurrencePatternRequest): string {
  const description = describeFrequency(pattern);

  if (pattern.frequency === "Once") return description;

  if (pattern.occurrenceCount !== null) {
    const times = pattern.occurrenceCount === 1 ? "vez" : "veces";
    return `${description} · ${pattern.occurrenceCount} ${times}`;
  }

  if (pattern.endDate !== null) {
    return `${description} · hasta el ${formatDateOnlyLabel(pattern.endDate)}`;
  }

  return description;
}

/**
 * El fin de la regla, como en el formulario: "Nunca", "Hasta el 16/06/2027" o "Después de 12 veces".
 * null en la única, que no tiene fin.
 */
export function describeEnd(pattern: RecurrencePatternRequest): string | null {
  if (pattern.frequency === "Once") return null;

  if (pattern.occurrenceCount !== null) {
    return `Después de ${pattern.occurrenceCount} ${pattern.occurrenceCount === 1 ? "vez" : "veces"}`;
  }

  if (pattern.endDate !== null) return `Hasta el ${formatDateOnlyLabel(pattern.endDate)}`;

  return "Nunca";
}

/**
 * Dónde termina la regla según el preview, al editar: la última fecha y cuántas quedan por venir.
 * null sin fin.
 */
export function describePreviewEnd(preview: RecurrencePreviewResponse): string | null {
  const { lastDueDate, remainingCount } = preview;

  if (!lastDueDate || remainingCount === null || remainingCount === undefined) return null;

  // Puede quedar alguna Vencida por resolver: no se dice que la regla queda Finalizada
  if (remainingCount === 0) return "No quedan vencimientos por venir";

  const remaining =
    remainingCount === 1 ? "queda 1 vencimiento" : `quedan ${remainingCount} vencimientos`;

  return `Termina el ${formatDateOnlyLabel(lastDueDate)} · ${remaining}`;
}
