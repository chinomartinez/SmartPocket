/**
 * Report Types
 * Tipos de datos de Reportes
 */

import type { IconDTO } from "../shared/sharedTypes";

/** Qué es un período: un mes o un año */
export type ReportGrouping = "Month" | "Year";

/**
 * Identifica a un grupo del desglose: su clase y, solo si es una categoría, su id
 * Alineado con ReportGroup.cs del backend
 */
export type ReportGroup =
  | { kind: "Category"; categoryId: number }
  | { kind: "Transfers" | "CreditCard" };

/**
 * Alineado con ReportEvolutionRequest.cs del backend
 */
export interface ReportEvolutionRequest {
  /** Todas de la misma moneda */
  accountIds: number[];
  grouping: ReportGrouping;
  /** Suma solo las transacciones de un grupo y de un tipo, sin cambiar los períodos */
  selection?: ReportGroupSelection;
}

/**
 * Un grupo del desglose elegido, con su tipo: "Transferencias" puede ser gasto o ingreso
 */
export interface ReportGroupSelection {
  group: ReportGroup;
  isIncome: boolean;
}

/**
 * Ingresos y gastos de un período, en la moneda de las cuentas elegidas
 * Alineado con ReportEvolutionPeriodDTO.cs del backend
 */
export interface ReportEvolutionPeriodDTO {
  /** Primer día del mes o del año, YYYY-MM-DD (DateOnly): identifica al período */
  periodStart: string;
  income: number;
  expense: number;
}

/**
 * Alineado con ReportBreakdownRequest.cs del backend
 */
export interface ReportBreakdownRequest {
  /** Todas de la misma moneda */
  accountIds: number[];
  grouping: ReportGrouping;
  /** Primer día del mes o del año, YYYY-MM-DD (DateOnly) */
  periodStart: string;
  isIncome: boolean;
}

/**
 * Alineado con ReportGroupTransactionsRequest.cs del backend
 */
export interface ReportGroupTransactionsRequest extends ReportBreakdownRequest {
  group: ReportGroup;
}

export interface ReportBreakdownCategoryDTO {
  id: number;
  name: string;
  icon: IconDTO;
}

/**
 * Un grupo del desglose con su monto, en la moneda de las cuentas elegidas. Lo identifica su clase y,
 * si es una categoría, el id de ella
 * Alineado con ReportBreakdownGroupDTO.cs del backend
 */
export type ReportBreakdownGroupDTO =
  | { kind: "Category"; category: ReportBreakdownCategoryDTO; amount: number }
  | { kind: "Transfers" | "CreditCard"; amount: number };
