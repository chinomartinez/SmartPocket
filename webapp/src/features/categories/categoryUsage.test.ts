import { describe, expect, it } from "vitest";
import { formatCategoryUsage } from "./categoryUsage";

describe("formatCategoryUsage", () => {
  it("incluye compras y suscripciones con tarjeta", () => {
    expect(
      formatCategoryUsage({
        transactionCount: 0,
        recurringTransactionCount: 0,
        occurrenceCount: 0,
        creditCardPurchaseCount: 1,
        creditCardSubscriptionCount: 2,
        isInUse: true,
      }),
    ).toBe("1 compra con tarjeta y 2 suscripciones con tarjeta");
  });
});
