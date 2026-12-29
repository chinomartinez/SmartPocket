/**
 * Lectura del link a una transacción manual. El link lo arma getManualTransactionPath.
 */

import { TRANSACTION_PARAM } from "@/router/routes";
import { getIdParam } from "@/utils/urlParams";

/**
 * Id de la transacción de la URL, o null si no está o no es un entero positivo.
 */
export function getLinkedTransactionId(searchParams: URLSearchParams): number | null {
  return getIdParam(searchParams, TRANSACTION_PARAM);
}
