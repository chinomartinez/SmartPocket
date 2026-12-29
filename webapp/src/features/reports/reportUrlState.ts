/**
 * Lo elegido en Reportes que vive en la URL: al volver atrás desde otra página se conserva, y al
 * entrar desde el menú empieza de cero.
 */

import type { ReportGroup, ReportGrouping } from "@/api/services/reports/reportTypes";
import { getIdParam } from "@/utils/urlParams";

export interface ReportUrlState {
  grouping: ReportGrouping;
  /** Primer día del período elegido (YYYY-MM-DD), o null para el actual */
  period: string | null;
  /** Tipo del desglose: ingresos o gastos */
  isIncome: boolean;
  /** Grupo del desglose elegido, del tipo de arriba, o null para todos */
  group: ReportGroup | null;
}

const DEFAULT_GROUPING: ReportGrouping = "Month";

const GROUPING_PARAM = "agrupar";
const PERIOD_PARAM = "periodo";
const TYPE_PARAM = "tipo";
const GROUP_PARAM = "categoria";

const GROUPING_VALUES: Record<ReportGrouping, string> = { Month: "mes", Year: "anio" };

const INCOME_VALUE = "ingresos";

/** Los grupos que no son una categoría. Una categoría va con su id */
const GROUP_VALUES: Record<Exclude<ReportGroup["kind"], "Category">, string> = {
  Transfers: "transferencias",
  CreditCard: "tarjeta",
};

/** En la URL un mes va como 2026-12 y un año como 2026 */
const PERIOD_FORMATS: Record<ReportGrouping, { pattern: RegExp; firstDaySuffix: string }> = {
  Month: { pattern: /^\d{4}-(0[1-9]|1[0-2])$/, firstDaySuffix: "-01" },
  Year: { pattern: /^\d{4}$/, firstDaySuffix: "-01-01" },
};

/**
 * Lee el estado de la URL. Lo que falta o no es válido queda en su valor inicial: Mes, el período
 * actual y el desglose de gastos, sin una categoría elegida.
 */
export function readReportUrlState(searchParams: URLSearchParams): ReportUrlState {
  const grouping: ReportGrouping =
    searchParams.get(GROUPING_PARAM) === GROUPING_VALUES.Year ? "Year" : DEFAULT_GROUPING;

  return {
    grouping,
    period: readPeriod(searchParams.get(PERIOD_PARAM), grouping),
    isIncome: searchParams.get(TYPE_PARAM) === INCOME_VALUE,
    group: readGroup(searchParams),
  };
}

/**
 * Devuelve los parámetros con el estado. Los valores iniciales no se escriben.
 */
export function writeReportUrlState(
  searchParams: URLSearchParams,
  { grouping, period, isIncome, group }: ReportUrlState,
): URLSearchParams {
  const next = new URLSearchParams(searchParams);

  if (grouping === DEFAULT_GROUPING) next.delete(GROUPING_PARAM);
  else next.set(GROUPING_PARAM, GROUPING_VALUES[grouping]);

  if (period === null) next.delete(PERIOD_PARAM);
  else next.set(PERIOD_PARAM, period.slice(0, -PERIOD_FORMATS[grouping].firstDaySuffix.length));

  if (isIncome) next.set(TYPE_PARAM, INCOME_VALUE);
  else next.delete(TYPE_PARAM);

  if (group === null) next.delete(GROUP_PARAM);
  else next.set(GROUP_PARAM, writeGroup(group));

  return next;
}

function readGroup(searchParams: URLSearchParams): ReportGroup | null {
  switch (searchParams.get(GROUP_PARAM)) {
    case GROUP_VALUES.Transfers:
      return { kind: "Transfers" };
    case GROUP_VALUES.CreditCard:
      return { kind: "CreditCard" };
    default: {
      const categoryId = getIdParam(searchParams, GROUP_PARAM);
      return categoryId === null ? null : { kind: "Category", categoryId };
    }
  }
}

function writeGroup(group: ReportGroup): string {
  return group.kind === "Category" ? String(group.categoryId) : GROUP_VALUES[group.kind];
}

function readPeriod(value: string | null, grouping: ReportGrouping): string | null {
  const { pattern, firstDaySuffix } = PERIOD_FORMATS[grouping];

  return value !== null && pattern.test(value) ? `${value}${firstDaySuffix}` : null;
}
