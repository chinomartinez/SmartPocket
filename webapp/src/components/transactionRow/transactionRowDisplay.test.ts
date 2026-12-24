import { describe, expect, it } from "vitest";
import type { TransactionRowDTO } from "@/api/services/transactions/transactionTypes";
import { getTransactionRowDisplay } from "./transactionRowDisplay";

// Gasto manual de 15000 ARS en "Supermercado", desde la Caja de ahorro
const manual: TransactionRowDTO = {
  id: 1,
  origin: "ManualEntry",
  account: { id: 1, name: "Caja de ahorro", icon: { code: "wallet", colorHex: "#FFFFFF" } },
  category: {
    id: 2,
    name: "Supermercado",
    isIncome: false,
    icon: { code: "cart", colorHex: "#22C55E" },
  },
  description: "Compra semanal",
  effectiveDate: "2026-12-20",
  isIncome: false,
  money: { amount: 15000, currencyCode: "ARS" },
};

// Pago de Netflix, de la ocurrencia de la regla 7 que vence el 05/12
const occurrence: TransactionRowDTO = {
  ...manual,
  id: 2,
  origin: "RecurringTransaction",
  description: "Netflix",
  occurrence: { recurringTransactionId: 7, dueDate: "2026-12-05" },
};

// Transferencia 12 de la Caja de ahorro al Broker, vista desde la Caja
const transferOut: TransactionRowDTO = {
  id: 3,
  origin: "Transfer",
  account: { id: 1, name: "Caja de ahorro", icon: { code: "wallet", colorHex: "#FFFFFF" } },
  transfer: {
    id: 12,
    otherAccount: { id: 5, name: "Broker", icon: { code: "bank", colorHex: "#FFFFFF" } },
  },
  effectiveDate: "2026-12-20",
  isIncome: false,
  money: { amount: 600000, currencyCode: "ARS" },
};

// La misma transferencia, vista desde el Broker
const transferIn: TransactionRowDTO = {
  ...transferOut,
  id: 4,
  account: { id: 5, name: "Broker", icon: { code: "bank", colorHex: "#FFFFFF" } },
  transfer: {
    id: 12,
    otherAccount: { id: 1, name: "Caja de ahorro", icon: { code: "wallet", colorHex: "#FFFFFF" } },
  },
  isIncome: true,
};

// Pago del resumen 31 de la Visa (tarjeta 4), desde la Caja de ahorro. No lleva descripción
const statementPayment: TransactionRowDTO = {
  id: 5,
  origin: "CreditCardStatementPayment",
  account: { id: 1, name: "Caja de ahorro", icon: { code: "wallet", colorHex: "#FFFFFF" } },
  statementPayment: {
    creditCardId: 4,
    creditCardName: "Visa Galicia",
    statementId: 31,
    statementDescription: "Resumen diciembre",
  },
  effectiveDate: "2026-12-20",
  isIncome: false,
  money: { amount: 85000, currencyCode: "ARS" },
};

describe("getTransactionRowDisplay", () => {
  it("una manual se titula y se ilustra con su categoría", () => {
    expect(getTransactionRowDisplay(manual)).toEqual({
      title: "Supermercado",
      icon: { code: "cart", colorHex: "#22C55E" },
      isRecurring: false,
    });
  });

  it("la de una ocurrencia usa su categoría y lleva la marca de recurrente", () => {
    expect(getTransactionRowDisplay(occurrence)).toEqual({
      title: "Supermercado",
      icon: { code: "cart", colorHex: "#22C55E" },
      isRecurring: true,
    });
  });

  it.each([
    ["el gasto se titula con la cuenta de destino", transferOut, "A Broker"],
    ["el ingreso se titula con la cuenta de origen", transferIn, "Desde Caja de ahorro"],
  ])("en una transferencia, %s y lleva el ícono de transferencia", (_, row, title) => {
    expect(getTransactionRowDisplay(row)).toEqual({
      title,
      icon: { code: "transfer", colorHex: "#8b5cf6" },
      isRecurring: false,
    });
  });

  it("un pago de resumen se titula con la tarjeta y el resumen y lleva el ícono de tarjeta", () => {
    expect(getTransactionRowDisplay(statementPayment)).toEqual({
      title: "Visa Galicia · Resumen diciembre",
      icon: { code: "credit-card", colorHex: "#3b82f6" },
      isRecurring: false,
    });
  });
});
