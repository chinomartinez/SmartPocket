/**
 * Id de un parámetro de la URL, o null si no está o no es un entero positivo.
 */
export function getIdParam(searchParams: URLSearchParams, name: string): number | null {
  const value = searchParams.get(name);
  return value !== null && /^[1-9]\d*$/.test(value) ? Number(value) : null;
}
