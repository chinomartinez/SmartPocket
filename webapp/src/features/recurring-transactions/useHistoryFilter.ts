/**
 * Estado del filtro de período del historial y el rango derivado para la API.
 */

import { useState } from "react";
import { getCurrentMonthToDateRange, type DateRange } from "@/utils/dateHelpers";
import { DEFAULT_HISTORY_PERIOD, getHistoryRange, type HistoryPeriod } from "./historyPeriod";

export function useHistoryFilter() {
  const [period, setPeriod] = useState<HistoryPeriod>(DEFAULT_HISTORY_PERIOD);
  const [customRange, setCustomRange] = useState<DateRange>(getCurrentMonthToDateRange);

  // Se calcula en cada render: así "Mes" sigue siendo el mes actual si cambia el día. La query
  // compara el rango por valor, así que un objeto nuevo con las mismas fechas no vuelve a pedirlo.
  const range = getHistoryRange(period, customRange);

  return { period, customRange, range, setPeriod, setCustomRange };
}
