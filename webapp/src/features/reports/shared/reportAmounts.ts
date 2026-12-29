/**
 * Cuentas de Reportes: el backend devuelve los montos y acá salen el ahorro y los porcentajes.
 */

export interface Savings {
  /** Negativo si se gastó más de lo que ingresó */
  amount: number;
  /** Proporción sobre los ingresos, o null si no hubo */
  ratio: number | null;
}

/**
 * Ahorro de un período: ingresos menos gastos.
 */
export function getSavings(income: number, expense: number): Savings {
  // Se redondea a centavos: la resta de decimales deja restos como 0.19999999999999998
  const amount = Math.round((income - expense) * 100) / 100;

  return { amount, ratio: getRatio(amount, income) };
}

/**
 * Qué parte del total es un monto, o null si el total es cero.
 */
export function getRatio(amount: number, total: number): number | null {
  return total === 0 ? null : amount / total;
}
