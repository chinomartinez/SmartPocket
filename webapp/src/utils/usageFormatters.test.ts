import { describe, expect, it } from "vitest";
import { formatUsageList } from "./usageFormatters";

describe("formatUsageList", () => {
  it("devuelve un texto vacío si no hay nada", () => {
    expect(formatUsageList([{ count: 0, singular: "regla", plural: "reglas" }])).toBe("");
  });

  it("usa el singular para una sola y el plural para varias", () => {
    expect(formatUsageList([{ count: 1, singular: "regla", plural: "reglas" }])).toBe("1 regla");
    expect(formatUsageList([{ count: 3, singular: "regla", plural: "reglas" }])).toBe("3 reglas");
  });

  it("une con comas y una 'y' antes de la última, salteando los ceros", () => {
    expect(
      formatUsageList([
        { count: 2, singular: "transacción", plural: "transacciones" },
        { count: 0, singular: "regla", plural: "reglas" },
        { count: 1, singular: "compra", plural: "compras" },
        { count: 4, singular: "suscripción", plural: "suscripciones" },
      ]),
    ).toBe("2 transacciones, 1 compra y 4 suscripciones");
  });
});
