/**
 * Lectura del link a los pagos de un resumen. El link lo arma getStatementPaymentsPath.
 */

import { CREDIT_CARD_PARAM, STATEMENT_PARAM } from "@/router/routes";
import { getIdParam } from "@/utils/urlParams";

export interface LinkedStatement {
  creditCardId: number;
  statementId: number;
}

/**
 * Tarjeta y resumen de la URL, o null si falta alguno o no es un entero positivo.
 */
export function getLinkedStatement(searchParams: URLSearchParams): LinkedStatement | null {
  const creditCardId = getIdParam(searchParams, CREDIT_CARD_PARAM);
  const statementId = getIdParam(searchParams, STATEMENT_PARAM);

  return creditCardId !== null && statementId !== null ? { creditCardId, statementId } : null;
}
