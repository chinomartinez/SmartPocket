/**
 * Currency Change
 * Aviso al elegir una cuenta con otra moneda que la anterior (H3)
 */

import type { CurrencyItemDTO } from "@/api/services/currencies/currencyItemDTO";
import { formatCurrency } from "@/utils/formatters";

/**
 * Devuelve el aviso de cambio de moneda, o null si la moneda no cambió.
 * Con monto muestra el mismo número en las dos monedas; sin monto, el nombre de las monedas.
 */
export function getCurrencyChangeWarning(
  amount: number | undefined,
  from: CurrencyItemDTO | undefined,
  to: CurrencyItemDTO | undefined,
): string | null {
  if (!from || !to || from.code === to.code) return null;

  const change =
    amount !== undefined && amount > 0
      ? `${formatCurrency(amount, from.code)} a ${formatCurrency(amount, to.code)}`
      : `${from.name} a ${to.name}`;

  return `Estás pasando de ${change}. Revisá el monto.`;
}
