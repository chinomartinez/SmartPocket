/**
 * Recurring Transaction Types
 * Tipos de datos para la gestión de transacciones recurrentes
 */

import type { CurrencyItemDTO } from "../currencies/currencyItemDTO";
import type { IconDTO } from "../shared/sharedTypes";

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
  isIncome: boolean;
  plannedAmount: number;
  firstDueDate: string; // YYYY-MM-DD (DateOnly)
  nextDueDate: string; // YYYY-MM-DD (DateOnly)
  currency: CurrencyItemDTO;
  account: RecurringTransactionAccountDTO;
  category: RecurringTransactionCategoryDTO;
}

// ============================================================================
// DTOs para Commands
// ============================================================================

export interface RecurringTransactionCreateCommand {
  accountId: number;
  categoryId: number;
  isIncome: boolean;
  description: string;
  plannedAmount: number;
  firstDueDate: string; // YYYY-MM-DD (DateOnly)
}

export interface RecurringTransactionCreateResponse {
  id: number;
}
