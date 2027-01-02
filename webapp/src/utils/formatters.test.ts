import { describe, expect, it } from "vitest";
import { formatCurrency, formatPercent, formatSignedCurrency } from "./formatters";

const normalizeSpaces = (value: string) => value.replace(/\u00a0/g, " ");

describe("formatCurrency", () => {
  it("formatea montos positivos en ARS con centavos", () => {
    expect(normalizeSpaces(formatCurrency(1000))).toBe("$ 1.000,00");
    expect(normalizeSpaces(formatCurrency(50.5))).toBe("$ 50,50");
  });

  it("formatea montos negativos", () => {
    expect(normalizeSpaces(formatCurrency(-1000))).toBe("-$ 1.000,00");
  });

  it("formatea cero correctamente", () => {
    expect(normalizeSpaces(formatCurrency(0))).toBe("$ 0,00");
  });

  it("redondea a dos decimales", () => {
    expect(normalizeSpaces(formatCurrency(123.456))).toBe("$ 123,46");
    expect(normalizeSpaces(formatCurrency(99.99))).toBe("$ 99,99");
  });

  it("formatea igual las demás monedas", () => {
    expect(normalizeSpaces(formatCurrency(1234.5, "USD"))).toBe("US$ 1.234,50");
  });
});

describe("formatSignedCurrency", () => {
  it("antepone el signo según el tipo", () => {
    expect(normalizeSpaces(formatSignedCurrency(1000, true))).toBe("+$ 1.000,00");
    expect(normalizeSpaces(formatSignedCurrency(-1000, false))).toBe("-$ 1.000,00");
  });
});

describe("formatPercent", () => {
  it.each([
    [0.324, "32,4 %"],
    [0.3245, "32,5 %"],
    [1, "100,0 %"],
    [12.5, "1.250,0 %"],
    [-0.1, "-10,0 %"],
    [-0.0004, "0,0 %"],
  ])("formatea %d como %s", (ratio, expected) => {
    expect(normalizeSpaces(formatPercent(ratio))).toBe(expected);
  });

  it("sin proporción muestra —", () => {
    expect(formatPercent(null)).toBe("—");
  });
});
