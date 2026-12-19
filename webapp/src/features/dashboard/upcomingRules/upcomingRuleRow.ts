/**
 * Datos que muestra una fila del widget de próximos.
 */

import type { UpcomingRuleDTO } from "@/api/services/dashboard/dashboardTypes";
import type { IconDTO } from "@/api/services/shared/sharedTypes";

export interface UpcomingRuleRow {
  description: string;
  isIncome: boolean;
  amount: number;
  currencyCode: string;
  icon: IconDTO;
}

/**
 * Lo que muestra la fila: los datos de su ocurrencia (en una Pendiente, los de su copia) o, sin
 * ocurrencia, los de la regla.
 */
export function getUpcomingRuleRow(rule: UpcomingRuleDTO): UpcomingRuleRow {
  const next = rule.nextOccurrence;

  return {
    description: next?.description ?? rule.description,
    isIncome: next?.isIncome ?? rule.isIncome,
    amount: next?.amount ?? rule.plannedAmount,
    currencyCode: (next ?? rule).currency.code,
    icon: (next ?? rule).category.icon,
  };
}
