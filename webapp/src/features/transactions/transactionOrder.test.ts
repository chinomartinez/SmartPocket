import { describe, expect, it } from "vitest";
import type { TransactionRowDTO } from "@/api/services/transactions/transactionTypes";
import { groupTransactions } from "./transactionOrder";

function row(id: number, effectiveDate: string, amount: number): TransactionRowDTO {
  return {
    id,
    origin: "ManualEntry",
    account: { id: 1, name: "Caja de ahorro", icon: { code: "bank", colorHex: "#FFFFFF" } },
    category: {
      id: 2,
      name: "Supermercado",
      isIncome: false,
      icon: { code: "shopping", colorHex: "#FFFFFF" },
    },
    effectiveDate,
    isIncome: false,
    money: { amount, currencyCode: "ARS" },
  };
}

// Como llegan de la API: de la más nueva a la más vieja. El 4 y el 1 tienen el mismo monto
const rows = [
  row(4, "2026-12-20", 500),
  row(3, "2026-12-20", 9000),
  row(2, "2026-12-15", 100),
  row(1, "2026-11-30", 500),
];

const summary = (orderBy: Parameters<typeof groupTransactions>[1]) =>
  groupTransactions(rows, orderBy).map(({ date, transactions }) => [
    date,
    transactions.map(({ id }) => id),
  ]);

describe("groupTransactions", () => {
  it("por fecha reciente agrupa por día, del más nuevo al más viejo", () => {
    expect(summary("date-desc")).toEqual([
      ["2026-12-20", [4, 3]],
      ["2026-12-15", [2]],
      ["2026-11-30", [1]],
    ]);
  });

  it("por fecha antigua invierte los días y las transacciones de cada día", () => {
    expect(summary("date-asc")).toEqual([
      ["2026-11-30", [1]],
      ["2026-12-15", [2]],
      ["2026-12-20", [3, 4]],
    ]);
  });

  it("por monto mayor devuelve un solo grupo sin fecha; a igual monto, primero la más nueva", () => {
    expect(summary("amount-desc")).toEqual([[null, [3, 4, 1, 2]]]);
  });

  it("por monto menor también pone primero la más nueva a igual monto", () => {
    expect(summary("amount-asc")).toEqual([[null, [2, 4, 1, 3]]]);
  });

  it("no cambia la lista recibida, que es la de la caché", () => {
    groupTransactions(rows, "amount-asc");
    groupTransactions(rows, "date-asc");

    expect(rows.map(({ id }) => id)).toEqual([4, 3, 2, 1]);
  });

  it.each(["date-desc", "amount-desc"] as const)("sin transacciones (%s) no hay grupos", (orderBy) => {
    expect(groupTransactions([], orderBy)).toEqual([]);
  });
});
