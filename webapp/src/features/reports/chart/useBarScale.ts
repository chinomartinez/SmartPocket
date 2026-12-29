/**
 * Mantiene la escala de las barras mientras se desliza el gráfico. La escribe en una variable CSS del
 * contenedor en cada cuadro, sin volver a renderizar las columnas.
 */

import { useLayoutEffect, useState, type RefObject } from "react";
import { getNextScale, getScaleMax, getVisibleColumns } from "./barScale";

const SCALE_VARIABLE = "--bar-scale";

/** Alto de una barra según la escala. No se pasa del alto del gráfico aunque el valor la supere */
export function getBarHeight(value: number): string {
  return `min(100%, ${value} / var(${SCALE_VARIABLE}) * 100%)`;
}

/**
 * @param scrollerRef El contenedor que se desliza; sus hijos son las columnas
 * @param values Los valores de cada columna, uno por serie
 * @returns La escala con las columnas quietas, para mostrarla como texto
 */
export function useBarScale(
  scrollerRef: RefObject<HTMLElement | null>,
  values: number[][],
): number {
  const [settledScale, setSettledScale] = useState(0);
  // El array es nuevo en cada render: la escala se reinicia solo si cambió algún valor
  const valuesKey = JSON.stringify(values);

  useLayoutEffect(() => {
    const scroller = scrollerRef.current;
    if (!scroller) return;

    const columnValues = JSON.parse(valuesKey) as number[][];
    const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)");
    let scale = 0;
    let frame = 0;
    let lastTime = 0;

    const measure = () =>
      getVisibleColumns({
        scrollLeft: scroller.scrollLeft,
        viewportWidth: scroller.clientWidth,
        columnWidth: scroller.firstElementChild?.getBoundingClientRect().width ?? 0,
        count: columnValues.length,
      });

    const moveTo = (next: number) => {
      scale = next;
      // Con todo en cero no hay barras; el 1 evita dividir por cero
      scroller.style.setProperty(SCALE_VARIABLE, String(scale || 1));
    };

    const step = (time: number) => {
      const target = getScaleMax(columnValues, measure());
      // El cuadro puede haber empezado antes del evento que lo pidió
      moveTo(
        reducedMotion.matches ? target : getNextScale(scale, target, Math.max(0, time - lastTime)),
      );
      lastTime = time;
      frame = scale === target ? 0 : requestAnimationFrame(step);
    };

    const update = () => {
      const visible = measure();
      setSettledScale(
        getScaleMax(columnValues, {
          ...visible,
          start: Math.round(visible.start),
        }),
      );
      if (frame) return;

      lastTime = performance.now();
      frame = requestAnimationFrame(step);
    };

    // Al abrir o con otros valores va directo, sin animar
    moveTo(getScaleMax(columnValues, measure()));

    scroller.addEventListener("scroll", update, { passive: true });
    // Avisa también al empezar a observar
    const observer = new ResizeObserver(update);
    observer.observe(scroller);

    return () => {
      cancelAnimationFrame(frame);
      scroller.removeEventListener("scroll", update);
      observer.disconnect();
    };
  }, [scrollerRef, valuesKey]);

  return settledScale;
}
