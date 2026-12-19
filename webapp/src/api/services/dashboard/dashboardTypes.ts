import type {
  OccurrenceItemDTO,
  RecurringTransactionAccountDTO,
  RecurringTransactionCategoryDTO,
} from "@/api/services/recurring-transactions/recurringTransactionTypes";
import type { CurrencyItemDTO } from "@/api/services/currencies/currencyItemDTO";

// ============================================================================
// Dashboard DTOs - AccountBalances
// ============================================================================

export interface AccountBalancesResponse {
  totalBalance: number;
  monthlyVariation: number;
}

// ============================================================================
// Dashboard DTOs - MonthlyBalances
// ============================================================================

export interface MonthlyBalanceDTO {
  income: MonthlyBalanceTypeDTO;
  expense: MonthlyBalanceTypeDTO;
  savings: MonthlyBalanceTypeDTO;
}

export interface MonthlyBalanceTypeDTO {
  amount: number;
  currencyCode: string;
  monthlyVariation: number;
}

// ============================================================================
// Dashboard DTOs - UpcomingRules
// ============================================================================

/**
 * Fila del widget de próximos: una regla Activa con lo de hoy sin resolver o lo próximo Programado,
 * y su cantidad de Vencidas.
 */
export interface UpcomingRuleDTO {
  recurringTransactionId: number;
  description: string;
  /** Sale de la categoría */
  isIncome: boolean;
  plannedAmount: number;
  currency: CurrencyItemDTO;
  account: RecurringTransactionAccountDTO;
  category: RecurringTransactionCategoryDTO;
  /** Pendientes con fecha anterior a hoy */
  overdueCount: number;
  /**
   * La Pendiente de hoy o la Programada más cercana. null si a la regla solo le quedan Vencidas
   * (un pago único vencido, o una regla cuyo fin ya pasó con el último sin pagar)
   */
  nextOccurrence: OccurrenceItemDTO | null;
}
