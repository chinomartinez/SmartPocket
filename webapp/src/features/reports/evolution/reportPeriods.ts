/**
 * Períodos de Reportes: cuál está elegido y cómo se nombran. Un período se identifica por su primer
 * día (YYYY-MM-DD).
 */

import type { ReportEvolutionPeriodDTO, ReportGrouping } from "@/api/services/reports/reportTypes";
import { formatDateOnlyLabel } from "@/utils/dateHelpers";

/**
 * El período elegido, o el actual (el último) si no hay ninguno o quedó fuera del rango.
 */
export function findSelectedPeriod(
  periods: ReportEvolutionPeriodDTO[],
  selected: string | null,
): ReportEvolutionPeriodDTO | undefined {
  return periods.find((period) => period.periodStart === selected) ?? periods.at(-1);
}

/**
 * Si el período elegido no está entre los de las cuentas elegidas. El actual (null) siempre vale.
 */
export function isPeriodOutOfRange(
  periods: ReportEvolutionPeriodDTO[],
  selected: string | null,
): boolean {
  return selected !== null && !periods.some((period) => period.periodStart === selected);
}

/**
 * Nombre completo del período: "Diciembre 2026" o "2026".
 */
export function formatPeriodName(periodStart: string, grouping: ReportGrouping): string {
  const year = formatYear(periodStart);
  if (grouping === "Year") return year;

  return `${capitalize(formatDateOnlyLabel(periodStart, { month: "long" }))} ${year}`;
}

/**
 * Nombre corto, para el eje del gráfico: el mes en tres letras con su año aparte, o el año.
 */
export function formatPeriodShort(
  periodStart: string,
  grouping: ReportGrouping,
): { label: string; sublabel?: string } {
  const year = formatYear(periodStart);
  if (grouping === "Year") return { label: year };

  // Septiembre se abrevia "sept": se corta para que todos tengan el mismo largo
  const month = formatDateOnlyLabel(periodStart, { month: "short" }).slice(0, 3);
  return { label: capitalize(month), sublabel: year };
}

function formatYear(periodStart: string): string {
  return formatDateOnlyLabel(periodStart, { year: "numeric" });
}

function capitalize(text: string): string {
  return text.charAt(0).toUpperCase() + text.slice(1);
}
