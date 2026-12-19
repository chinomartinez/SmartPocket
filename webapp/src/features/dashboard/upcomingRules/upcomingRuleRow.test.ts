import { describe, expect, it } from "vitest";
import type { UpcomingRuleDTO } from "@/api/services/dashboard/dashboardTypes";
import { getUpcomingRuleRow } from "./upcomingRuleRow";

// La regla hoy: Internet, 25000 ARS, categoría "Servicios"
const rule: UpcomingRuleDTO = {
  recurringTransactionId: 1,
  description: "Internet",
  isIncome: false,
  plannedAmount: 25000,
  currency: { code: "ARS", name: "Peso argentino", symbol: "$" },
  account: { id: 1, name: "Caja", icon: { code: "wallet", colorHex: "#FFFFFF" } },
  category: { id: 2, name: "Servicios", icon: { code: "home", colorHex: "#FFFFFF" } },
  overdueCount: 0,
  nextOccurrence: null,
};

describe("getUpcomingRuleRow", () => {
  it("con ocurrencia muestra sus datos: en una Pendiente, los de su copia aunque la regla haya cambiado", () => {
    const withPendingCopy: UpcomingRuleDTO = {
      ...rule,
      nextOccurrence: {
        recurringTransactionId: 1,
        dueDate: "2026-12-19",
        status: "Pending",
        confirmedBy: null,
        autoConfirmFailed: false,
        paymentDate: null,
        description: "Internet viejo",
        isIncome: false,
        amount: 20000,
        currency: { code: "USD", name: "Dólar", symbol: "US$" },
        account: { id: 3, name: "Banco", icon: { code: "bank", colorHex: "#000000" } },
        category: { id: 4, name: "Hogar", icon: { code: "wifi", colorHex: "#000000" } },
        disappearsOnUndo: false,
      },
    };

    expect(getUpcomingRuleRow(withPendingCopy)).toEqual({
      description: "Internet viejo",
      isIncome: false,
      amount: 20000,
      currencyCode: "USD",
      icon: { code: "wifi", colorHex: "#000000" },
    });
  });

  it("sin ocurrencia (solo tiene vencidas) muestra los datos de la regla", () => {
    expect(getUpcomingRuleRow(rule)).toEqual({
      description: "Internet",
      isIncome: false,
      amount: 25000,
      currencyCode: "ARS",
      icon: { code: "home", colorHex: "#FFFFFF" },
    });
  });
});
