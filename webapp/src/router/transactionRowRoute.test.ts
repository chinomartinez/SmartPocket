import { describe, expect, it } from "vitest";
import type { TransactionRowDTO } from "@/api/services/transactions/transactionTypes";
import { getTransactionRowRoute } from "./transactionRowRoute";

const manual: TransactionRowDTO = {
  id: 1,
  origin: "ManualEntry",
  account: { id: 1, name: "Caja de ahorro", icon: { code: "wallet", colorHex: "#FFFFFF" } },
  category: { id: 2, name: "Supermercado", isIncome: false, icon: { code: "cart", colorHex: "#FFFFFF" } },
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

// Gasto de la transferencia 12, de la Caja de ahorro al Broker
const transfer: TransactionRowDTO = {
  id: 3,
  origin: "Transfer",
  account: manual.account,
  transfer: {
    id: 12,
    otherAccount: { id: 5, name: "Broker", icon: { code: "bank", colorHex: "#FFFFFF" } },
  },
  effectiveDate: "2026-12-20",
  isIncome: false,
  money: { amount: 600000, currencyCode: "ARS" },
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

describe("getTransactionRowRoute", () => {
  it("una manual no navega: abre su diálogo en la misma pantalla", () => {
    expect(getTransactionRowRoute(manual)).toBeNull();
  });

  it("la de una ocurrencia va al detalle de su regla, con el vencimiento", () => {
    expect(getTransactionRowRoute(occurrence)).toBe("/recurring/7?vencimiento=2026-12-05");
  });

  it("la de una transferencia va a Transferencias, con el id de la transferencia", () => {
    expect(getTransactionRowRoute(transfer)).toBe("/transfers?transferencia=12");
  });

  it("la de un pago de resumen va a Tarjetas, con la tarjeta y el resumen", () => {
    expect(getTransactionRowRoute(statementPayment)).toBe("/credit-cards?tarjeta=4&resumen=31");
  });
});
