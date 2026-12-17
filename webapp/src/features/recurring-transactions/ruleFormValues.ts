/**
 * Valores iniciales del formulario de la regla, para crear y para editar.
 */

import type { RecurringTransactionDetailDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { todayDateOnly } from "@/utils/dateHelpers";
import type { RecurringTransactionFormValues } from "./recurringTransactionSchema";

export function getCreateValues(principalAccountId?: number): RecurringTransactionFormValues {
  return {
    isIncome: false,
    description: "",
    accountId: principalAccountId ?? 0,
    categoryId: 0,
    plannedAmount: 0,
    autoConfirm: false,
    frequency: "Monthly",
    interval: 1,
    // No se preselecciona ningún día
    daysOfWeek: [],
    daysOfMonth: [],
    startDate: todayDateOnly(),
    endType: "never",
    endDate: "",
    occurrenceCount: undefined,
  };
}

/**
 * Los datos actuales de la regla. "Comienza el" viene con la fecha de la regla, aunque sea pasada (C8).
 */
export function getEditValues(rule: RecurringTransactionDetailDTO): RecurringTransactionFormValues {
  const endType =
    rule.occurrenceCount !== null ? "count" : rule.endDate !== null ? "date" : "never";

  return {
    isIncome: rule.isIncome,
    description: rule.description,
    accountId: rule.account.id,
    categoryId: rule.category.id,
    plannedAmount: rule.plannedAmount,
    autoConfirm: rule.autoConfirm,
    frequency: rule.frequency,
    interval: rule.interval,
    daysOfWeek: rule.daysOfWeek,
    daysOfMonth: rule.daysOfMonth,
    startDate: rule.startDate,
    endType,
    endDate: rule.endDate ?? "",
    occurrenceCount: rule.occurrenceCount ?? undefined,
  };
}
