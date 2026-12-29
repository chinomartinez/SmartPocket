/**
 * Orden y grupos de la lista de Transacciones según "Ordenar por".
 */

import type { TransactionRowDTO } from "@/api/services/transactions/transactionTypes";
import type { OrderBy } from "./transactionFilterParams";

export interface TransactionGroup {
  /** Día del grupo (YYYY-MM-DD), o null si la lista no se agrupa por día */
  date: string | null;
  transactions: TransactionRowDTO[];
}

/**
 * Por fecha agrupa por día; por monto devuelve un solo grupo sin fecha. Las transacciones tienen que
 * venir de la más nueva a la más vieja, como las devuelve la API: así quedan las de igual monto.
 */
export function groupTransactions(
  transactions: TransactionRowDTO[],
  orderBy: OrderBy,
): TransactionGroup[] {
  if (transactions.length === 0) return [];

  switch (orderBy) {
    case "date-desc":
      return groupByDay(transactions);
    case "date-asc":
      return groupByDay([...transactions].reverse());
    case "amount-desc":
      return [
        {
          date: null,
          transactions: [...transactions].sort((a, b) => b.money.amount - a.money.amount),
        },
      ];
    case "amount-asc":
      return [
        {
          date: null,
          transactions: [...transactions].sort((a, b) => a.money.amount - b.money.amount),
        },
      ];
  }
}

/**
 * Agrupa por día sin cambiar el orden
 */
function groupByDay(transactions: TransactionRowDTO[]): TransactionGroup[] {
  const days = new Map<string, TransactionRowDTO[]>();

  for (const transaction of transactions) {
    const day = days.get(transaction.effectiveDate);
    if (day) day.push(transaction);
    else days.set(transaction.effectiveDate, [transaction]);
  }

  return [...days].map(([date, dayTransactions]) => ({ date, transactions: dayTransactions }));
}
