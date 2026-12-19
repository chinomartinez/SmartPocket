import { describe, expect, it } from "vitest";
import type { RecurringTransactionDetailDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { getEditValues } from "./ruleFormValues";

const rule: RecurringTransactionDetailDTO = {
  id: 1,
  description: "Alquiler",
  isIncome: false,
  plannedAmount: 150000,
  frequency: "Monthly",
  interval: 1,
  daysOfWeek: [],
  daysOfMonth: [10],
  startDate: "2026-09-09",
  endDate: null,
  occurrenceCount: 12,
  status: "Active",
  cancelledOn: null,
  nextOccurrenceDate: "2027-01-10",
  overdueCount: 0,
  currency: { code: "ARS", name: "Peso argentino", symbol: "$" },
  account: { id: 3, name: "Caja", icon: { code: "wallet", colorHex: "#FFFFFF" } },
  category: { id: 4, name: "Vivienda", icon: { code: "home", colorHex: "#FFFFFF" } },
  autoConfirm: true,
  overdue: [],
  nextOccurrences: [],
  registeredPaymentCount: 0,
};

describe("getEditValues", () => {
  it("carga la plantilla, el patrón, \"Comienza el\" y la confirmación automática de la regla", () => {
    // Act
    const values = getEditValues(rule);

    // Assert
    expect(values).toEqual({
      isIncome: false,
      description: "Alquiler",
      accountId: 3,
      categoryId: 4,
      plannedAmount: 150000,
      autoConfirm: true,
      frequency: "Monthly",
      interval: 1,
      daysOfWeek: [],
      daysOfMonth: [10],
      startDate: "2026-09-09",
      endType: "count",
      endDate: "",
      occurrenceCount: 12,
    });
  });

  it.each([
    ["por fecha", { endDate: "2027-06-30", occurrenceCount: null }, "date"],
    ["sin fin", { endDate: null, occurrenceCount: null }, "never"],
  ] as const)("toma el fin %s", (_label, end, endType) => {
    // Act
    const values = getEditValues({ ...rule, ...end });

    // Assert
    expect(values.endType).toBe(endType);
    expect(values.endDate).toBe(end.endDate ?? "");
    expect(values.occurrenceCount).toBeUndefined();
  });
});
