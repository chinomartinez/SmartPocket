/**
 * Búsqueda y orden de Transacciones en la URL: al volver atrás desde la página dueña de una
 * transacción se conservan, y al entrar de nuevo desde el menú empiezan vacíos.
 */

const ORDER_BY_VALUES = ["date-desc", "date-asc", "amount-desc", "amount-asc"] as const;

export type OrderBy = (typeof ORDER_BY_VALUES)[number];

/**
 * Filtros temporales: viven en la URL, no en localStorage
 */
export interface TemporaryFilters {
  search: string;
  orderBy: OrderBy;
}

export const DEFAULT_TEMPORARY_FILTERS: TemporaryFilters = {
  search: "",
  orderBy: "date-desc",
};

const SEARCH_PARAM = "buscar";
const ORDER_PARAM = "orden";

/**
 * Lee la búsqueda y el orden de la URL. Lo que falta o no es válido queda en su valor por defecto.
 */
export function readTemporaryFilters(searchParams: URLSearchParams): TemporaryFilters {
  const orderBy = ORDER_BY_VALUES.find((value) => value === searchParams.get(ORDER_PARAM));

  return {
    search: searchParams.get(SEARCH_PARAM) ?? DEFAULT_TEMPORARY_FILTERS.search,
    orderBy: orderBy ?? DEFAULT_TEMPORARY_FILTERS.orderBy,
  };
}

/**
 * Devuelve los parámetros con la búsqueda y el orden. Los valores por defecto no se escriben.
 */
export function writeTemporaryFilters(
  searchParams: URLSearchParams,
  { search, orderBy }: TemporaryFilters,
): URLSearchParams {
  const next = new URLSearchParams(searchParams);

  if (search === DEFAULT_TEMPORARY_FILTERS.search) next.delete(SEARCH_PARAM);
  else next.set(SEARCH_PARAM, search);

  if (orderBy === DEFAULT_TEMPORARY_FILTERS.orderBy) next.delete(ORDER_PARAM);
  else next.set(ORDER_PARAM, orderBy);

  return next;
}
