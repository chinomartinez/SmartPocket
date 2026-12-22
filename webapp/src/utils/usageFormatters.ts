/**
 * Une cantidades de lo que usa algo (por ejemplo, una cuenta o una categoría) en un texto.
 */

export interface UsageItem {
  count: number;
  singular: string;
  plural: string;
}

/**
 * Une las cantidades distintas de cero: "3 transacciones, 1 regla de Recurrentes y 2 compras con tarjeta".
 * Devuelve un texto vacío si no hay ninguna.
 */
export function formatUsageList(items: UsageItem[]): string {
  const parts = items
    .filter((item) => item.count > 0)
    .map((item) => `${item.count} ${item.count === 1 ? item.singular : item.plural}`);

  if (parts.length <= 1) return parts.join("");

  return `${parts.slice(0, -1).join(", ")} y ${parts[parts.length - 1]}`;
}
