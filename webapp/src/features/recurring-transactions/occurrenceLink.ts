/**
 * Lectura del link al pago de una ocurrencia. El link lo arma getOccurrencePaymentPath.
 */

import { DUE_DATE_PARAM } from "@/router/routes";
import { isValidDateOnly } from "@/utils/dateHelpers";

/**
 * Vencimiento de la URL, o null si no está o no es una fecha válida.
 */
export function getLinkedDueDate(searchParams: URLSearchParams): string | null {
  const dueDate = searchParams.get(DUE_DATE_PARAM);
  return dueDate !== null && isValidDateOnly(dueDate) ? dueDate : null;
}
