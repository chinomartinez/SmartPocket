/**
 * Lectura del link a una transferencia. El link lo arma getTransferPath.
 */

import { TRANSFER_PARAM } from "@/router/routes";
import { getIdParam } from "@/utils/urlParams";

/**
 * Id de la transferencia de la URL, o null si no está o no es un entero positivo.
 */
export function getLinkedTransferId(searchParams: URLSearchParams): number | null {
  return getIdParam(searchParams, TRANSFER_PARAM);
}
