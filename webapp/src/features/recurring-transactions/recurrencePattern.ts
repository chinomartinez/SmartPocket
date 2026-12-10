/**
 * Recurrence Pattern helpers
 * Funciones puras para el patrón de recurrencia del formulario y la lista.
 * El cálculo de fechas vive en el backend (preview); acá solo se valida y se describe.
 */

import type {
  RecurrenceFrequency,
  RecurrencePatternRequest,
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

function parseDateOnly(dateOnly: string): [number, number, number] {
  const [year, month, day] = dateOnly.split("-").map(Number);
  return [year, month, day];
}

/**
 * Día de la semana de una fecha date-only (0 = domingo), sin depender de la zona horaria.
 */
export function getWeekDay(dateOnly: string): WeekDay {
  const [year, month, day] = parseDateOnly(dateOnly);
  return new Date(Date.UTC(year, month - 1, day)).getUTCDay() as WeekDay;
}

/**
 * Día del mes de una fecha date-only.
 */
export function getDayOfMonth(dateOnly: string): number {
  return parseDateOnly(dateOnly)[2];
}

function daysInMonth(year: number, month: number): number {
  return new Date(Date.UTC(year, month, 0)).getUTCDate();
}

type FirstDueDateFields = Pick<
  RecurrencePatternFormValues,
  "frequency" | "firstDueDate" | "daysOfWeek" | "daysOfMonth"
>;

/**
 * Indica si el primer vencimiento cae en uno de los días elegidos.
 * En mensual considera el ajuste a fin de mes: [31] incluye el 28/02.
 * Si no hay días elegidos devuelve true: ese error se informa en los días.
 */
export function includesFirstDueDate(values: FirstDueDateFields): boolean {
  const { frequency, firstDueDate, daysOfWeek, daysOfMonth } = values;

  if (frequency === "Weekly" && daysOfWeek.length > 0) {
    return daysOfWeek.includes(getWeekDay(firstDueDate));
  }

  if (frequency === "Monthly" && daysOfMonth.length > 0) {
    const [year, month, day] = parseDateOnly(firstDueDate);
    const lastDay = daysInMonth(year, month);
    return daysOfMonth.some((chosen) => Math.min(chosen, lastDay) === day);
  }

  return true;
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
    firstDueDate: values.firstDueDate,
    endDate: !isOnce && values.endType === "date" ? values.endDate : null,
    occurrenceCount:
      !isOnce && values.endType === "count" ? (values.occurrenceCount ?? null) : null,
  };
}

function joinWithAnd(items: string[]): string {
  if (items.length <= 1) return items.join("");
  return `${items.slice(0, -1).join(", ")} y ${items[items.length - 1]}`;
}

function describeFrequency(pattern: RecurrencePatternRequest): string {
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
      const date = formatDateOnlyLabel(pattern.firstDueDate, { day: "2-digit", month: "2-digit" });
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
