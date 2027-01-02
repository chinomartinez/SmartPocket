/**
 * Formatea un monto con un código ISO 4217, por ejemplo ARS, USD o EUR, siempre con centavos.
 */
export function formatCurrency(
  amount: number,
  currencyCode: string = "ARS",
  locale: string = "es-AR",
): string {
  return new Intl.NumberFormat(locale, {
    style: "currency",
    currency: currencyCode,
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  }).format(amount);
}

/**
 * Formatea un monto compacto con un código ISO 4217.
 */
export function formatCompactCurrency(
  amount: number,
  currencyCode: string = "ARS",
  locale: string = "es-AR",
): string {
  return new Intl.NumberFormat(locale, {
    style: "currency",
    currency: currencyCode,
    notation: "compact",
    maximumFractionDigits: 1,
  }).format(amount);
}

/**
 * Formatea un monto con signo usando un código ISO 4217.
 */
export function formatSignedCurrency(
  amount: number,
  isIncome: boolean,
  currencyCode: string = "ARS",
  locale: string = "es-AR",
): string {
  const sign = isIncome ? "+" : "-";
  return `${sign}${formatCurrency(Math.abs(amount), currencyCode, locale)}`;
}

/**
 * Formatea una proporción como porcentaje con un decimal: 0.324 es "32,4 %". Sin proporción
 * (null), por ejemplo porque el total es cero, muestra "—".
 */
export function formatPercent(ratio: number | null, locale: string = "es-AR"): string {
  if (ratio === null) return "—";

  // El "|| 0" evita mostrar "-0,0 %"
  const percent = Math.round(ratio * 1000) / 10 || 0;
  const formatted = new Intl.NumberFormat(locale, {
    minimumFractionDigits: 1,
    maximumFractionDigits: 1,
  }).format(percent);

  return `${formatted}\u00a0%`;
}
