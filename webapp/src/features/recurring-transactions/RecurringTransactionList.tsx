/**
 * Recurring Transaction List
 * Lista de reglas con su patrón y próximo vencimiento
 */

import { IconBox } from "@/components/iconBoxes/IconBox";
import { Badge } from "@/components/ui/badge";
import { ErrorAlert } from "@/components/ErrorAlert";
import { formatDateOnlyLabel } from "@/utils/dateHelpers";
import { formatSignedCurrency } from "@/utils/formatters";
import type { RecurringTransactionGetDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import type { ApiError } from "@/api/types";
import { describeRecurrence } from "./recurrencePattern";

interface RecurringTransactionListProps {
  recurringTransactions: RecurringTransactionGetDTO[];
  isLoading: boolean;
  error: ApiError | null;
}

export function RecurringTransactionList({
  recurringTransactions,
  isLoading,
  error,
}: RecurringTransactionListProps) {
  if (isLoading) {
    return (
      <div className="space-y-3">
        {[1, 2, 3].map((i) => (
          <div key={i} className="glass-card animate-pulse rounded-xl p-4">
            <div className="flex items-center gap-3">
              <div className="h-10 w-10 rounded-lg bg-muted" />
              <div className="flex-1 space-y-2">
                <div className="h-4 w-1/3 rounded bg-muted" />
                <div className="h-3 w-1/4 rounded bg-muted" />
              </div>
              <div className="h-4 w-24 rounded bg-muted" />
            </div>
          </div>
        ))}
      </div>
    );
  }

  if (error) {
    return <ErrorAlert error={error} />;
  }

  if (!recurringTransactions.length) {
    return (
      <div className="glass-card rounded-2xl p-12 text-center">
        <div className="mb-6 text-6xl">📅</div>
        <h3 className="mb-4 text-2xl font-semibold text-foreground">
          No tenés pagos ni ingresos programados
        </h3>
        <p className="text-text-quaternary">
          Creá una regla recurrente para ver acá su próximo vencimiento.
        </p>
      </div>
    );
  }

  return (
    <div className="space-y-3">
      {recurringTransactions.map((recurringTransaction) => (
        <div
          key={recurringTransaction.id}
          className="glass-card flex items-center justify-between gap-4 rounded-xl p-4"
        >
          <div className="flex min-w-0 flex-1 items-center gap-3">
            <IconBox
              icon={recurringTransaction.category.icon}
              size="sm"
              shape="rounded"
              backgroundOpacity={20}
            />
            <div className="min-w-0 flex-1">
              <div className="flex flex-wrap items-center gap-2">
                <p className="truncate text-sm font-medium text-foreground">
                  {recurringTransaction.description}
                </p>
                <Badge
                  variant="outline"
                  className={
                    recurringTransaction.isIncome
                      ? "border-emerald-500/40 text-emerald-500"
                      : "border-red-500/40 text-red-400"
                  }
                >
                  {recurringTransaction.isIncome ? "Ingreso" : "Gasto"}
                </Badge>
              </div>
              <p className="mt-1 truncate text-xs text-text-quaternary">
                {recurringTransaction.account.name} · {recurringTransaction.category.name}
              </p>
              <p className="mt-0.5 truncate text-xs text-muted-foreground">
                {describeRecurrence(recurringTransaction)}
              </p>
            </div>
          </div>

          <div className="ml-3 shrink-0 text-right">
            <p
              className={
                recurringTransaction.isIncome
                  ? "text-sm font-semibold text-emerald-500"
                  : "text-sm font-semibold text-red-400"
              }
            >
              {formatSignedCurrency(
                recurringTransaction.plannedAmount,
                recurringTransaction.isIncome,
                recurringTransaction.currency.code,
              )}
            </p>
            <p className="mt-1 whitespace-nowrap text-xs text-muted-foreground">
              {recurringTransaction.nextDueDate
                ? `Próximo: ${formatDateOnlyLabel(recurringTransaction.nextDueDate)}`
                : "Sin próximos vencimientos"}
            </p>
          </div>
        </div>
      ))}
    </div>
  );
}
