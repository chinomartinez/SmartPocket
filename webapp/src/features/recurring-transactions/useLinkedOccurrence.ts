/**
 * Ocurrencia de la URL cuyo pago se edita en el detalle de la regla (H54). Se busca aparte, así que
 * abre aunque no esté en el período del historial.
 */

import { useEffect } from "react";
import { useSearchParams } from "react-router-dom";
import { toast } from "sonner";
import { useOccurrence } from "@/api/services/recurring-transactions/useRecurringTransactions";
import type { OccurrenceItemDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { useClearSearchParams } from "@/hooks/useClearSearchParams";
import { DUE_DATE_PARAM } from "@/router/routes";
import { getLinkedDueDate } from "./occurrenceLink";

const LINK_PARAMS = [DUE_DATE_PARAM];

export function useLinkedOccurrence(ruleId: number): {
  /** La Confirmada de la URL; null si no hay o todavía no cargó */
  linkedOccurrence: OccurrenceItemDTO | null;
  clearLink: () => void;
} {
  const [searchParams] = useSearchParams();
  const { data: occurrence, error } = useOccurrence(ruleId, getLinkedDueDate(searchParams));

  const clearLink = useClearSearchParams(LINK_PARAMS);

  // Solo una Confirmada tiene un pago para editar. Si ya no lo está (por ejemplo, se deshizo) o no
  // existe, se quita el parámetro: si quedara, confirmarla desde esta página abriría el diálogo de
  // editar. Con otro error queda, para que recargar vuelva a intentar.
  const isMissing = error?.statusCode === 404;
  const isNotConfirmed = occurrence !== undefined && occurrence.status !== "Confirmed";

  useEffect(() => {
    if (!isMissing && !isNotConfirmed) return;

    // El 404 ya lo avisa el manejo central de errores
    if (isNotConfirmed) toast.info("Esa ocurrencia no tiene un pago para editar.");
    clearLink();
  }, [isMissing, isNotConfirmed, clearLink]);

  return {
    linkedOccurrence: occurrence?.status === "Confirmed" ? occurrence : null,
    clearLink,
  };
}
