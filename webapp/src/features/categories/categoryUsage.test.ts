import { describe, expect, it } from "vitest";
import { formatCategoryUsage, getTypeChangeState } from "./categoryUsage";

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

describe("getTypeChangeState", () => {
  const notInUse = {
    transactionCount: 0,
    recurringTransactionCount: 0,
    occurrenceCount: 0,
    creditCardPurchaseCount: 0,
    creditCardSubscriptionCount: 0,
    isInUse: false,
  };

  it("permite cambiar el tipo si la categoría no está en uso", () => {
    expect(getTypeChangeState(notInUse, false)).toEqual({ canChange: true });
  });

  it("no lo permite mientras consulta, aunque haya una respuesta anterior", () => {
    expect(getTypeChangeState(notInUse, true)).toEqual({ canChange: false });
  });

  it("no lo permite sin respuesta", () => {
    expect(getTypeChangeState(undefined, false)).toEqual({ canChange: false });
  });

  it("si está en uso, dice qué la usa", () => {
    expect(
      getTypeChangeState({ ...notInUse, transactionCount: 12, recurringTransactionCount: 1, isInUse: true }, false),
    ).toEqual({
      canChange: false,
      reason: "Tiene 12 transacciones y 1 regla de Recurrentes: una categoría en uso no puede cambiar de tipo.",
    });
  });
});
