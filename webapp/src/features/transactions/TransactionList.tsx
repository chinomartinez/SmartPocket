/**
 * TransactionList Component
 * Listado de transacciones, agrupadas por día al ordenar por fecha, + resumen total
 */

import { ErrorAlert } from "@/components/ErrorAlert";
import { TransactionRow } from "@/components/transactionRow/TransactionRow";
import { formatSignedCurrency } from "@/utils/formatters";
import { formatDateOnlyLabel } from "@/utils/dateHelpers";
import type { TransactionRowDTO } from "@/api/services/transactions/transactionTypes";
import type { ApiError } from "@/api/types";
import type { OrderBy } from "./transactionFilterParams";
import { groupTransactions } from "./transactionOrder";

// ============================================================================
// Types
// ============================================================================

interface TransactionListProps {
  transactions: TransactionRowDTO[];
  isLoading: boolean;
  error: ApiError | null;
  isIncome: boolean; // Para mostrar el total según tipo seleccionado
  orderBy: OrderBy;
  onOpenManual: (transaction: TransactionRowDTO) => void;
}

// ============================================================================
// Helper Functions
// ============================================================================

/**
 * Calcula el total de transacciones según tipo
 */
function calculateTotal(transactions: TransactionRowDTO[], isIncome: boolean): number {
  return transactions
    .filter((tx) => tx.isIncome === isIncome)
    .reduce((sum, tx) => sum + tx.money.amount, 0);
}

// ============================================================================
// Component
// ============================================================================

export function TransactionList({
  transactions,
  isLoading,
  error,
  isIncome,
  orderBy,
  onOpenManual,
}: TransactionListProps) {
  // ========================================================================
  // Loading State
  // ========================================================================

  if (isLoading) {
    return (
      <div className="space-y-4">
        {/* Skeleton para el total */}
        <div className="glass-card rounded-xl border border-white/10 py-3 px-4 mb-4 animate-pulse">
          <div className="h-6 bg-muted rounded w-1/3" />
        </div>
        {/* Skeleton para las transacciones */}
        {[1, 2, 3].map((i) => (
          <div key={i} className="glass-card rounded-xl p-4 animate-pulse">
            <div className="h-5 bg-muted rounded w-1/4 mb-3" />
            <div className="space-y-2">
              {[1, 2].map((j) => (
                <div key={j} className="flex items-center gap-3">
                  <div className="w-10 h-10 bg-muted rounded-lg" />
                  <div className="flex-1 space-y-2">
                    <div className="h-4 bg-muted rounded w-1/3" />
                    <div className="h-3 bg-muted rounded w-1/4" />
                  </div>
                  <div className="h-4 bg-muted rounded w-20" />
                </div>
              ))}
            </div>
          </div>
        ))}
      </div>
    );
  }

  // ========================================================================
  // Error State
  // ========================================================================

  if (error) {
    return <ErrorAlert error={error} />;
  }

  // ========================================================================
  // Empty State
  // ========================================================================

  if (!transactions.length) {
    return (
      <div className="glass-card rounded-2xl p-12 text-center">
        <div className="text-6xl mb-6">🔍</div>
        <h3 className="text-2xl font-semibold text-foreground mb-4">No hay transacciones</h3>
        <p className="text-text-quaternary">
          Intenta cambiar los filtros o el periodo seleccionado
        </p>
      </div>
    );
  }

  // ========================================================================
  // Data Rendering
  // ========================================================================

  const transactionGroups = groupTransactions(transactions, orderBy);
  const totalAmount = calculateTotal(transactions, isIncome);

  // Obtener símbolo de moneda de la primera transacción
  // Asumimos que todas las transacciones tienen la misma moneda
  const currencyCode = transactions[0]?.money.currencyCode || "ARS";

  return (
    <>
      {/* ====================================================================== */}
      {/* Transaction Summary - Total compacto */}
      {/* ====================================================================== */}
      <div className="glass-card rounded-xl border border-white/10 py-1.5 px-3 mb-4">
        <div className="flex items-center justify-between">
          <span className="text-sm text-text-secondary">
            Total {isIncome ? "ingresos" : "gastos"}
          </span>
          <span className={`text-lg font-bold ${isIncome ? "text-emerald-400" : "text-red-400"}`}>
            {formatSignedCurrency(totalAmount, isIncome, currencyCode)}
          </span>
        </div>
      </div>

      {/* ====================================================================== */}
      {/* Transaction List - Agrupada por día, salvo al ordenar por monto */}
      {/* ====================================================================== */}
      <div className="space-y-4">
        {transactionGroups.map((group) => (
          <div key={group.date ?? "all"}>
            {/* Date Header */}
            {group.date !== null && (
              <div className="mb-2">
                <h3 className="text-base font-semibold text-foreground">
                  {formatDateOnlyLabel(group.date)}
                </h3>
              </div>
            )}

            <div className="space-y-2">
              {group.transactions.map((transaction) => (
                <TransactionRow
                  key={transaction.id}
                  transaction={transaction}
                  variant="list"
                  showDate={group.date === null}
                  onOpenManual={onOpenManual}
                />
              ))}
            </div>
          </div>
        ))}
      </div>
    </>
  );
}
