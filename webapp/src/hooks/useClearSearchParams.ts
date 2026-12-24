/**
 * useClearSearchParams Hook
 * Devuelve una función que quita parámetros de la URL. Reemplaza la entrada del historial, para que
 * volver atrás no reabra lo que abrían. Si no hay ninguno, no navega.
 */

import { useCallback } from "react";
import { useSearchParams } from "react-router-dom";

/**
 * @param names Parámetros a quitar. Tiene que ser una constante de módulo: si cambia en cada
 * render, la función también
 */
export function useClearSearchParams(names: readonly string[]): () => void {
  const [searchParams, setSearchParams] = useSearchParams();
  const hasParams = names.some((name) => searchParams.has(name));

  return useCallback(() => {
    if (!hasParams) return;

    setSearchParams(
      (prev) => {
        const next = new URLSearchParams(prev);
        names.forEach((name) => next.delete(name));
        return next;
      },
      { replace: true },
    );
  }, [hasParams, names, setSearchParams]);
}
