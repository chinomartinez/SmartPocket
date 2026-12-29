/**
 * Transacción manual de la URL que se abre en Transacciones. Se carga por id, así que abre aunque no
 * entre en los filtros.
 */

import { useEffect } from "react";
import { useSearchParams } from "react-router-dom";
import { useManualTransaction } from "@/api/services/transactions/useTransactions";
import { useClearSearchParams } from "@/hooks/useClearSearchParams";
import { TRANSACTION_PARAM } from "@/router/routes";
import { getLinkedTransactionId } from "./transactionLink";

const LINK_PARAMS = [TRANSACTION_PARAM];

export function useLinkedTransaction(): {
  /** Id de la transacción de la URL; null si no hay o no se pudo cargar */
  linkedTransactionId: number | null;
  clearLink: () => void;
} {
  const [searchParams] = useSearchParams();
  const id = getLinkedTransactionId(searchParams);
  const { data: transaction, error } = useManualTransaction(id);

  const clearLink = useClearSearchParams(LINK_PARAMS);

  // Si la transacción no existe o no es manual se quita el parámetro; el 404 ya lo avisa el manejo
  // central de errores. Con otro error queda, para que recargar vuelva a intentar.
  const isMissing = id !== null && error?.statusCode === 404;

  useEffect(() => {
    if (isMissing) clearLink();
  }, [isMissing, clearLink]);

  // Si falla una recarga con los datos ya cargados, el diálogo sigue abierto: no se pierde lo que
  // se estaba editando
  const failedToLoad = error !== null && transaction === undefined;

  return { linkedTransactionId: failedToLoad ? null : id, clearLink };
}
