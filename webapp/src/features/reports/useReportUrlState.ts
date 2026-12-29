/**
 * Agrupación, período, tipo del desglose y categoría elegidos en Reportes, en la URL.
 *
 * Elegir una categoría suma una entrada al historial: volver atrás lleva al desglose. Los demás
 * cambios la reemplazan, para que volver atrás no recorra cada período que se fue tocando.
 */

import { useEffect, useRef } from "react";
import { useLocation, useNavigate, useNavigationType, useSearchParams } from "react-router-dom";
import type { ReportGroup, ReportGrouping } from "@/api/services/reports/reportTypes";
import { readReportUrlState, writeReportUrlState, type ReportUrlState } from "./reportUrlState";

/** Estado de la entrada de una categoría elegida en el desglose: la anterior es el desglose */
const FROM_BREAKDOWN = { isFromBreakdown: true };

export function useReportUrlState() {
  const [searchParams, setSearchParams] = useSearchParams();
  const { state: locationState } = useLocation();
  const navigationType = useNavigationType();
  const navigate = useNavigate();

  const urlState = readReportUrlState(searchParams);
  const { grouping, period, group } = urlState;

  const update = (
    changes: Partial<ReportUrlState>,
    options: { replace: boolean; state: unknown } = { replace: true, state: locationState },
  ) => {
    setSearchParams(
      (prev) => writeReportUrlState(prev, { ...readReportUrlState(prev), ...changes }),
      options,
    );
  };

  // La entrada del desglose guarda el período que había al elegir la categoría. Si se cambió dentro
  // de ella, al volver atrás se conserva el último. Entrar desde el menú no es volver atrás (POP)
  const lastInGroupRef = useRef<Pick<ReportUrlState, "grouping" | "period"> | null>(null);
  useEffect(() => {
    if (group) {
      lastInGroupRef.current = { grouping, period };
      return;
    }

    const last = lastInGroupRef.current;
    lastInGroupRef.current = null;
    if (!last || navigationType !== "POP") return;
    if (last.grouping !== grouping || last.period !== period) update(last);
  });

  return {
    ...urlState,
    /** Al cambiar de agrupación se elige siempre el período actual y se conserva la categoría */
    setGrouping: (next: ReportGrouping) => update({ grouping: next, period: null }),
    setPeriod: (next: string | null) => update({ period: next }),
    setIsIncome: (next: boolean) => update({ isIncome: next }),
    selectGroup: (next: ReportGroup) =>
      update({ group: next }, { replace: false, state: FROM_BREAKDOWN }),
    /** Vuelve al desglose. Es lo mismo que volver atrás, salvo que se haya entrado directo por la URL */
    leaveGroup: () => {
      if (locationState?.isFromBreakdown) navigate(-1);
      else update({ group: null });
    },
    /** Quita de la URL una categoría que no existe */
    removeGroup: () => update({ group: null }, { replace: true, state: null }),
  };
}
