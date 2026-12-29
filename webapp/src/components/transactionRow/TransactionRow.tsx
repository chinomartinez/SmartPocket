/**
 * TransactionRow Component
 * Fila de transacción de la lista de Transacciones, de los recientes del dashboard y de Reportes
 */

import { Link } from "react-router-dom";
import { CalendarDaysIcon } from "@heroicons/react/24/outline";
import { IconBox } from "@/components/iconBoxes/IconBox";
import type { TransactionRowDTO } from "@/api/services/transactions/transactionTypes";
import { formatDateOnlyLabel, formatRelativeDateOnly } from "@/utils/dateHelpers";
import { formatSignedCurrency } from "@/utils/formatters";
import { getManualTransactionPath } from "@/router/routes";
import { getTransactionRowRoute } from "@/router/transactionRowRoute";
import { cn } from "@/utils/utils";
import { getTransactionRowDisplay } from "./transactionRowDisplay";

/**
 * - `list`: card de una lista. La fecha y la cuenta se muestran solo con `showDate` y `showAccount`,
 *   porque Transacciones suele agrupar por día y ya filtra por cuenta.
 * - `compact`: fila de los recientes, con la fecha y la cuenta.
 */
export type TransactionRowVariant = "list" | "compact";

interface TransactionRowProps {
  transaction: TransactionRowDTO;
  variant: TransactionRowVariant;
  /** En la variante `list`, muestra la fecha: la lista no está agrupada por día */
  showDate?: boolean;
  /** En la variante `list`, muestra la cuenta: la lista junta varias */
  showAccount?: boolean;
  /**
   * Abre el diálogo de la transacción manual en la misma pantalla. Sin esto, la manual es un link a
   * Transacciones. Las demás filas son siempre links a la página dueña de su origen.
   */
  onOpenManual?: (transaction: TransactionRowDTO) => void;
}

interface VariantClasses {
  container: string;
  content?: string;
  subtitle?: string;
  amountBox: string;
  amount?: string;
}

const VARIANT_CLASSES: Record<TransactionRowVariant, VariantClasses> = {
  list: {
    container: "glass-card flex items-center justify-between p-4 rounded-xl hover:scale-[1.01]",
    content: "flex-1",
    amountBox: "ml-3",
    amount: "whitespace-nowrap",
  },
  compact: {
    container:
      "flex items-center justify-between py-3 sm:border-b sm:border-border-subtle sm:last:border-b-0 hover:px-3 hover:rounded-xl",
    subtitle: "truncate",
    amountBox: "shrink-0",
  },
};

export function TransactionRow({
  transaction,
  variant,
  showDate = false,
  showAccount = false,
  onOpenManual,
}: TransactionRowProps) {
  const { title, icon, isRecurring } = getTransactionRowDisplay(transaction);
  const route =
    getTransactionRowRoute(transaction) ??
    (onOpenManual ? null : getManualTransactionPath(transaction.id));
  const classes = VARIANT_CLASSES[variant];

  const heading =
    variant === "compact" && transaction.description
      ? `${title} · ${transaction.description}`
      : title;
  const details =
    variant === "list"
      ? [
          showDate && formatDateOnlyLabel(transaction.effectiveDate),
          showAccount && transaction.account.name,
          transaction.description,
        ]
          .filter(Boolean)
          .join(" · ")
      : `${formatRelativeDateOnly(transaction.effectiveDate)} · ${transaction.account.name}`;

  const className = cn(
    "group/item w-full text-left hover:bg-hover-muted transition-all cursor-pointer",
    classes.container,
  );

  const content = (
    <>
      {/* Left: Icon + título */}
      <div className="flex min-w-0 flex-1 items-center space-x-3">
        <IconBox icon={icon} size="sm" shape="rounded" backgroundOpacity={20} animated />
        <div className={cn("min-w-0", classes.content)}>
          <div className="flex items-center gap-1.5">
            <p className="truncate text-sm font-medium text-foreground">{heading}</p>
            {isRecurring && (
              <span title="Recurrente" className="shrink-0 text-text-quaternary">
                <CalendarDaysIcon className="h-4 w-4" aria-hidden="true" />
                <span className="sr-only">Recurrente</span>
              </span>
            )}
          </div>
          <p className={cn("text-xs text-text-quaternary", classes.subtitle)}>{details}</p>
        </div>
      </div>

      {/* Right: Amount */}
      <div className={cn("text-right", classes.amountBox)}>
        <p
          className={cn(
            "text-sm font-semibold",
            transaction.isIncome ? "text-emerald-400" : "text-red-400",
            classes.amount,
          )}
        >
          {formatSignedCurrency(
            transaction.money.amount,
            transaction.isIncome,
            transaction.money.currencyCode,
          )}
        </p>
      </div>
    </>
  );

  if (route) {
    return (
      <Link to={route} className={className}>
        {content}
      </Link>
    );
  }

  return (
    <button type="button" onClick={() => onOpenManual?.(transaction)} className={className}>
      {content}
    </button>
  );
}
