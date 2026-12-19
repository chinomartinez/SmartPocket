/**
 * Aviso de cambio de moneda debajo del selector de cuenta (H3: avisar al elegir una cuenta con
 * otra moneda). No muestra nada si no hay aviso.
 */

interface CurrencyChangeWarningProps {
  /** El texto de getCurrencyChangeWarning */
  warning: string | null;
}

export function CurrencyChangeWarning({ warning }: CurrencyChangeWarningProps) {
  if (!warning) return null;

  return (
    <p role="status" className="text-xs text-amber-500">
      {warning}
    </p>
  );
}
