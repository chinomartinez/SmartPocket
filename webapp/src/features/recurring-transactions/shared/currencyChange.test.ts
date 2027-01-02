import { describe, expect, it } from "vitest";
import type { CurrencyItemDTO } from "@/api/services/currencies/currencyItemDTO";
import { getCurrencyChangeWarning } from "./currencyChange";

const pesos: CurrencyItemDTO = { code: "ARS", name: "Peso argentino", symbol: "$" };
const dollars: CurrencyItemDTO = { code: "USD", name: "Dólar estadounidense", symbol: "US$" };

describe("getCurrencyChangeWarning", () => {
  it("avisa el cambio de moneda con el monto en las dos monedas", () => {
    // Act
    const result = getCurrencyChangeWarning(100000, pesos, dollars);

    // Assert
    expect(result).toBe("Estás pasando de $ 100.000,00 a US$ 100.000,00. Revisá el monto.");
  });

  it.each([0, undefined])("sin monto (%s) avisa con el nombre de las monedas", (amount) => {
    // Act
    const result = getCurrencyChangeWarning(amount, pesos, dollars);

    // Assert
    expect(result).toBe(
      "Estás pasando de Peso argentino a Dólar estadounidense. Revisá el monto.",
    );
  });

  it.each<[string, CurrencyItemDTO | undefined, CurrencyItemDTO | undefined]>([
    ["la misma moneda", pesos, { ...pesos }],
    ["no había cuenta elegida", undefined, dollars],
    ["no hay cuenta elegida", pesos, undefined],
  ])("no avisa si %s", (_label, from, to) => {
    // Act
    const result = getCurrencyChangeWarning(100000, from, to);

    // Assert
    expect(result).toBeNull();
  });
});
