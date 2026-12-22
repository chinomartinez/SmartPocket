import type { IconDTO } from "../shared/sharedTypes";

/*
 * Category Types
 * Tipos de datos para la gestión de categorías
 */

// ============================================================================
// DTOs para Querys
// ============================================================================
export interface CategoryGetDTO {
  id: number;
  name: string;
  icon: IconDTO;
  isIncome: boolean;
  isDefault: boolean;
}

export interface CategoryByIdDTO {
  id: number;
  name: string;
  icon: IconDTO;
  isIncome: boolean;
  isDefault: boolean;
}

// ============================================================================
// DTOs para Mutations
// ============================================================================
export interface CategoryCreateCommand {
  name: string;
  icon: IconDTO;
  isIncome: boolean;
}

export interface CategoryCreateResponse {
  id: number;
}

// ============================================================================
// DTOs para Reorder
// ============================================================================
export interface CategoryReorderItem {
  id: number;
  sortOrder: number;
}

export interface CategoryReorderCommand {
  items: CategoryReorderItem[];
}

/**
 * Lo que usa una categoría. Una categoría en uso no se puede eliminar.
 */
export interface CategoryUsageDTO {
  transactionCount: number;
  recurringTransactionCount: number;
  /** Ocurrencias guardadas con esta categoría, de reglas que hoy usan otra */
  occurrenceCount: number;
  creditCardPurchaseCount: number;
  creditCardSubscriptionCount: number;
  isInUse: boolean;
}
