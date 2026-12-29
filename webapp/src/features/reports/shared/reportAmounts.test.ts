import { describe, expect, it } from "vitest";
import { formatPercent } from "@/utils/formatters";
import { getRatio, getSavings } from "./reportAmounts";

const normalizeSpaces = (value: string) => value.replace(/\u00a0/g, " ");

describe("getSavings", () => {
  it.each([
    // El ejemplo de la spec, con las dos cuentas y solo con Banco
    [1_000_000, 700_000, 300_000, "30,0 %"],
    [1_000_000, 900_000, 100_000, "10,0 %"],
    // Se gastó más de lo que ingresó
    [700_000, 800_000, -100_000, "-14,3 %"],
    [500, 500, 0, "0,0 %"],
  ])("de %d de ingresos y %d de gastos quedan %d (%s)", (income, expense, amount, percent) => {
    const savings = getSavings(income, expense);

    expect(savings.amount).toBe(amount);
    expect(normalizeSpaces(formatPercent(savings.ratio))).toBe(percent);
  });

  it("sin ingresos el porcentaje es —", () => {
    const savings = getSavings(0, 800);

    expect(savings.amount).toBe(-800);
    expect(formatPercent(savings.ratio)).toBe("—");
  });

  it("redondea el monto a centavos", () => {
    expect(getSavings(0.3, 0.1).amount).toBe(0.2);
  });
});

describe("getRatio", () => {
  it("se muestra redondeado a un decimal", () => {
    expect(normalizeSpaces(formatPercent(getRatio(1, 3)))).toBe("33,3 %");
    expect(normalizeSpaces(formatPercent(getRatio(2, 3)))).toBe("66,7 %");
  });

  it("sin total no hay porcentaje", () => {
    expect(getRatio(0, 0)).toBeNull();
  });
});
