/**
 * Resumen de la URL cuyos pagos se abren en Tarjetas: es a donde llevan las filas de Transacciones
 * y de los recientes. Se carga por id, así que abre aunque no esté en la página actual de resúmenes.
 */

import { useEffect } from "react";
import { useSearchParams } from "react-router-dom";
import { useCreditCardStatementById } from "@/api/services/credit-cards/useCreditCards";
import { useClearSearchParams } from "@/hooks/useClearSearchParams";
import { CREDIT_CARD_PARAM, STATEMENT_PARAM } from "@/router/routes";
import { getLinkedStatement, type LinkedStatement } from "./statementLink";

const LINK_PARAMS = [CREDIT_CARD_PARAM, STATEMENT_PARAM];

export function useLinkedStatement(): {
  /** Tarjeta y resumen de la URL; null si no hay o no se pudo cargar */
  linkedStatement: LinkedStatement | null;
  clearLink: () => void;
} {
  const [searchParams] = useSearchParams();
  const linkedStatement = getLinkedStatement(searchParams);
  const { data: statement, error } = useCreditCardStatementById(linkedStatement?.statementId ?? 0);

  const clearLink = useClearSearchParams(LINK_PARAMS);

  // Si el resumen no existe o es de otra tarjeta se quitan los parámetros; el 404 ya lo avisa el
  // manejo central de errores. Con otro error quedan, para que recargar vuelva a intentar.
  const isOtherCard =
    linkedStatement !== null &&
    statement !== undefined &&
    statement.creditCardId !== linkedStatement.creditCardId;
  const isMissing = linkedStatement !== null && error?.statusCode === 404;

  useEffect(() => {
    if (isMissing || isOtherCard) clearLink();
  }, [isMissing, isOtherCard, clearLink]);

  // Si falla una recarga con los datos ya cargados, el diálogo sigue abierto: no se pierde lo que
  // se estaba editando
  const failedToLoad = error !== null && statement === undefined;

  return { linkedStatement: failedToLoad || isOtherCard ? null : linkedStatement, clearLink };
}
