/**
 * Escala de las barras: el monto que ocupa todo el alto del gráfico.
 *
 * Sale de las columnas a la vista, para que un mes viejo no quede invisible al lado de los montos de
 * hoy. Las que ya no se ven también pesan, cada vez menos cuanto más lejos están: así, cuando un pico
 * sale de la vista, las demás barras crecen de a poco y no saltan al techo.
 */

/**
 * Cada cuántas columnas de distancia pesa la mitad un valor que no está a la vista. Con muchas columnas
 * es más lento: la misma barra sigue a la vista mientras se desliza, y se nota más que cambie de altura.
 */
const HALF_WEIGHT_COLUMNS = { few: 6, many: 10 };

/** Desde cuántas columnas a la vista son muchas: en el celular entran 5 y en escritorio 12 */
const MANY_COLUMNS = 8;

/** Cuánto tarda la escala en acercarse a su valor, en milisegundos. Más alto es más lento */
const EASING_MS = 180;

/** Diferencia con el valor final, en proporción, que ya no se nota */
const SETTLED_RATIO = 0.001;

/** Columnas a la vista. `start` tiene decimales mientras se desliza */
export interface VisibleColumns {
  start: number;
  count: number;
}

interface ScrollPosition {
  scrollLeft: number;
  viewportWidth: number;
  columnWidth: number;
  count: number;
}

export function getVisibleColumns({
  scrollLeft,
  viewportWidth,
  columnWidth,
  count,
}: ScrollPosition): VisibleColumns {
  if (columnWidth <= 0) return { start: 0, count };

  return {
    start: scrollLeft / columnWidth,
    count: Math.min(Math.round(viewportWidth / columnWidth), count),
  };
}

/**
 * El valor más alto, sea de la serie que sea, contando menos los que están lejos de la vista.
 * @param values Los valores de cada columna, uno por serie
 */
export function getScaleMax(values: number[][], { start, count }: VisibleColumns): number {
  const end = start + count - 1;
  const halfWeight = count >= MANY_COLUMNS ? HALF_WEIGHT_COLUMNS.many : HALF_WEIGHT_COLUMNS.few;

  return values.reduce((max, columnValues, index) => {
    const distance = Math.max(0, start - index, index - end);
    const weight = 0.5 ** (distance / halfWeight);
    return Math.max(max, ...columnValues.map((value) => value * weight));
  }, 0);
}

/**
 * El paso siguiente de la escala hacia `target`, para que las barras se acomoden de a poco. Avanza en
 * proporción y no en monto: así crecer y achicarse tardan lo mismo.
 */
export function getNextScale(current: number, target: number, elapsedMs: number): number {
  if (current <= 0 || target <= 0) return target;

  const next = target * (current / target) ** Math.exp(-elapsedMs / EASING_MS);
  return Math.abs(next / target - 1) < SETTLED_RATIO ? target : next;
}
