import { describe, expect, it } from "vitest";
import { formatAccountUsage } from "./accountUsage";

describe("formatAccountUsage", () => {
  it("describe transacciones, reglas y ocurrencias guardadas", () => {
    expect(
      formatAccountUsage({
        transactionCount: 120,
        recurringTransactionCount: 2,
        occurrenceCount: 1,
        isInUse: true,
      }),
    ).toBe("120 transacciones, 2 reglas de Recurrentes y 1 ocurrencia guardada de Recurrentes");
  });
});
