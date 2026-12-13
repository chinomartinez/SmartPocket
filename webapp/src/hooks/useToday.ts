/**
 * useToday Hook
 * Devuelve la fecha local de hoy (YYYY-MM-DD) y la actualiza cuando cambia el día:
 * al volver a la pestaña y una vez por minuto. Así una pantalla abierta de un día
 * para otro no sigue pidiendo datos con la fecha de ayer.
 */

import { useEffect, useState } from "react";
import { todayDateOnly } from "@/utils/dateHelpers";

const CHECK_INTERVAL_MS = 60_000;

export function useToday(): string {
  const [today, setToday] = useState(todayDateOnly);

  useEffect(() => {
    // Mismo string: React no vuelve a renderizar.
    const refresh = () => setToday(todayDateOnly());

    const intervalId = setInterval(refresh, CHECK_INTERVAL_MS);
    window.addEventListener("focus", refresh);
    document.addEventListener("visibilitychange", refresh);

    return () => {
      clearInterval(intervalId);
      window.removeEventListener("focus", refresh);
      document.removeEventListener("visibilitychange", refresh);
    };
  }, []);

  return today;
}
