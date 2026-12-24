/**
 * Transferencia de la URL que se abre en Transferencias: es a donde llevan las filas de
 * Transacciones y de los recientes. Se carga por id, así que abre aunque no entre en los filtros.
 */

import { useEffect } from "react";
import { useSearchParams } from "react-router-dom";
import { useTransfer } from "@/api/services/transfers/useTransfers";
import { useClearSearchParams } from "@/hooks/useClearSearchParams";
import { TRANSFER_PARAM } from "@/router/routes";
import { getLinkedTransferId } from "./transferLink";

const LINK_PARAMS = [TRANSFER_PARAM];

export function useLinkedTransfer(): {
  /** Id de la transferencia de la URL; null si no hay o no se pudo cargar */
  linkedTransferId: number | null;
  clearLink: () => void;
} {
  const [searchParams] = useSearchParams();
  const id = getLinkedTransferId(searchParams);
  const { data: transfer, error } = useTransfer(id);

  const clearLink = useClearSearchParams(LINK_PARAMS);

  // Si la transferencia no existe se quita el parámetro; el 404 ya lo avisa el manejo central de
  // errores. Con otro error queda, para que recargar vuelva a intentar.
  const isMissing = id !== null && error?.statusCode === 404;

  useEffect(() => {
    if (isMissing) clearLink();
  }, [isMissing, clearLink]);

  // Si falla una recarga con los datos ya cargados, el diálogo sigue abierto: no se pierde lo que
  // se estaba editando
  const failedToLoad = error !== null && transfer === undefined;

  return { linkedTransferId: failedToLoad ? null : id, clearLink };
}
