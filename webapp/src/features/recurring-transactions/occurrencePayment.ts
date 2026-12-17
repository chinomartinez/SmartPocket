/**
 * Diálogo del pago de una ocurrencia: confirmarla o editar la transacción de una Confirmada (H31).
 */

import type { UpcomingOccurrenceDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import type { OccurrencePaymentFormValues } from "./occurrencePaymentSchema";

/** Confirmar crea el pago; editar corrige el de una Confirmada */
export type OccurrencePaymentMode = "confirm" | "edit";

/**
 * Valores con los que abre el diálogo. Al confirmar, la copia de la plantilla con la fecha de pago
 * de hoy (H22); al editar, la transacción, con su fecha de pago.
 */
export function getOccurrencePaymentValues(
  occurrence: UpcomingOccurrenceDTO | null,
  mode: OccurrencePaymentMode,
  today: string,
): OccurrencePaymentFormValues {
  return {
    amount: occurrence?.amount ?? 0,
    paymentDate: (mode === "edit" ? occurrence?.paymentDate : null) ?? today,
    accountId: occurrence?.account.id ?? 0,
    categoryId: occurrence?.category.id ?? 0,
    description: occurrence?.description ?? "",
  };
}

/**
 * Texto del botón: al confirmar, un gasto se paga y un ingreso se cobra; al editar, se guardan
 * los cambios.
 */
export function getPaymentSubmitLabel(mode: OccurrencePaymentMode, isIncome: boolean): string {
  if (mode === "edit") return "Guardar cambios";
  return isIncome ? "Registrar cobro" : "Registrar pago";
}
