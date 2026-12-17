import { describe, expect, it } from "vitest";
import type { UpcomingOccurrenceDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { getOccurrencePaymentValues, getPaymentSubmitLabel } from "./occurrencePayment";

const confirmed: UpcomingOccurrenceDTO = {
  recurringTransactionId: 1,
  dueDate: "2026-12-10",
  status: "Confirmed",
  confirmedBy: "Automatic",
  autoConfirmFailed: false,
  paymentDate: "2026-12-09",
  description: "Netflix diciembre",
  isIncome: false,
  amount: 9500,
  currency: { code: "ARS", name: "Peso argentino", symbol: "$" },
  account: { id: 3, name: "Tarjeta", icon: { code: "card", colorHex: "#FFFFFF" } },
  category: { id: 4, name: "Suscripciones", icon: { code: "tv", colorHex: "#FFFFFF" } },
  disappearsOnUndo: false,
};

describe("getOccurrencePaymentValues", () => {
  it("al confirmar precarga la copia de la plantilla con la fecha de pago de hoy", () => {
    const pending: UpcomingOccurrenceDTO = {
      ...confirmed,
      status: "Pending",
      confirmedBy: null,
      paymentDate: null,
      description: "Netflix",
      amount: 9000,
    };

    expect(getOccurrencePaymentValues(pending, "confirm", "2026-12-13")).toEqual({
      amount: 9000,
      paymentDate: "2026-12-13",
      accountId: 3,
      categoryId: 4,
      description: "Netflix",
    });
  });

  it("al editar precarga la transacción, con su fecha de pago", () => {
    expect(getOccurrencePaymentValues(confirmed, "edit", "2026-12-13")).toEqual({
      amount: 9500,
      paymentDate: "2026-12-09",
      accountId: 3,
      categoryId: 4,
      description: "Netflix diciembre",
    });
  });

  it("sin ocurrencia deja el formulario vacío", () => {
    expect(getOccurrencePaymentValues(null, "confirm", "2026-12-13")).toEqual({
      amount: 0,
      paymentDate: "2026-12-13",
      accountId: 0,
      categoryId: 0,
      description: "",
    });
  });
});

describe("getPaymentSubmitLabel", () => {
  it.each<["confirm" | "edit", boolean, string]>([
    ["confirm", false, "Registrar pago"],
    ["confirm", true, "Registrar cobro"],
    ["edit", false, "Guardar cambios"],
    ["edit", true, "Guardar cambios"],
  ])("%s, ingreso %s: %s", (mode, isIncome, expected) => {
    expect(getPaymentSubmitLabel(mode, isIncome)).toBe(expected);
  });
});
