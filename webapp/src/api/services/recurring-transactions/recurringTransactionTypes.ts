/**
 * Recurring Transaction Types
 * Tipos de datos para la gestión de transacciones recurrentes
 */

import type { CurrencyItemDTO } from "../currencies/currencyItemDTO";
import type { IconDTO } from "../shared/sharedTypes";

// ============================================================================
// Patrón de recurrencia
// ============================================================================

export type RecurrenceFrequency = "Once" | "Daily" | "Weekly" | "Monthly" | "Yearly";

/**
 * Día de la semana: 0 = domingo ... 6 = sábado (igual que Date.getDay y DayOfWeek de .NET).
 */
export type WeekDay = 0 | 1 | 2 | 3 | 4 | 5 | 6;

export interface RecurrencePatternRequest {
  frequency: RecurrenceFrequency;
  interval: number;
  daysOfWeek: WeekDay[];
  daysOfMonth: number[];
  /** "Comienza el" ("Fecha" en la única) */
  startDate: string; // YYYY-MM-DD (DateOnly)
  endDate: string | null; // YYYY-MM-DD (DateOnly)
  occurrenceCount: number | null;
}

// ============================================================================
// DTOs para Querys
// ============================================================================

export interface RecurringTransactionAccountDTO {
  id: number;
  name: string;
  icon: IconDTO;
}

export interface RecurringTransactionCategoryDTO {
  id: number;
  name: string;
  icon: IconDTO;
}

export interface RecurringTransactionGetDTO {
  id: number;
  description: string;
  /** Sale de la categoría */
  isIncome: boolean;
  plannedAmount: number;
  frequency: RecurrenceFrequency;
  interval: number;
  daysOfWeek: WeekDay[];
  daysOfMonth: number[];
  startDate: string; // YYYY-MM-DD (DateOnly)
  endDate: string | null; // YYYY-MM-DD (DateOnly)
  occurrenceCount: number | null;
  nextDueDate: string | null; // YYYY-MM-DD (DateOnly); null si ya no tiene ocurrencias
  currency: CurrencyItemDTO;
  account: RecurringTransactionAccountDTO;
  category: RecurringTransactionCategoryDTO;
}

// ============================================================================
// DTOs para Commands
// ============================================================================

export interface RecurringTransactionCreateCommand extends RecurrencePatternRequest {
  accountId: number;
  categoryId: number;
  description: string;
  plannedAmount: number;
}

export interface RecurringTransactionCreateResponse {
  id: number;
}

export interface RecurrencePreviewResponse {
  /** El primero es el primer vencimiento */
  dueDates: string[]; // YYYY-MM-DD (DateOnly)
}
