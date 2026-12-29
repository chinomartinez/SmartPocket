import { describe, expect, it } from "vitest";
import {
  findSelectedPeriod,
  formatPeriodName,
  formatPeriodShort,
  isPeriodOutOfRange,
} from "./reportPeriods";

const november = { periodStart: "2026-11-01", income: 10, expense: 5 };
const december = { periodStart: "2026-12-01", income: 20, expense: 15 };

describe("findSelectedPeriod", () => {
  it("devuelve el período elegido", () => {
    expect(findSelectedPeriod([november, december], "2026-11-01")).toBe(november);
  });

  it("sin período elegido devuelve el actual, que es el último", () => {
    expect(findSelectedPeriod([november, december], null)).toBe(december);
  });

  it.each(["2026-10-01", "2027-01-01"])("fuera del rango (%s) devuelve el actual", (period) => {
    expect(findSelectedPeriod([november, december], period)).toBe(december);
  });

  it("sin períodos no hay ninguno elegido", () => {
    expect(findSelectedPeriod([], null)).toBeUndefined();
  });
});

describe("isPeriodOutOfRange", () => {
  it.each(["2026-11-01", "2026-12-01"])("%s está en el rango", (period) => {
    expect(isPeriodOutOfRange([november, december], period)).toBe(false);
  });

  it.each(["2026-10-01", "2027-01-01"])("%s está fuera del rango", (period) => {
    expect(isPeriodOutOfRange([november, december], period)).toBe(true);
  });

  it("el actual (null) nunca está fuera del rango", () => {
    expect(isPeriodOutOfRange([], null)).toBe(false);
  });

  it("sin períodos, cualquiera está fuera del rango", () => {
    expect(isPeriodOutOfRange([], "2026-11-01")).toBe(true);
  });
});

describe("formatPeriodName", () => {
  it("nombra el mes con su año", () => {
    expect(formatPeriodName("2026-12-01", "Month")).toBe("Diciembre 2026");
  });

  it("nombra el año", () => {
    expect(formatPeriodName("2026-01-01", "Year")).toBe("2026");
  });
});

describe("formatPeriodShort", () => {
  it.each([
    ["2026-01-01", "Ene"],
    ["2026-09-01", "Sep"],
    ["2026-12-01", "Dic"],
  ])("abrevia el mes de %s como %s y deja el año aparte", (period, label) => {
    expect(formatPeriodShort(period, "Month")).toEqual({ label, sublabel: "2026" });
  });

  it("el año no lleva nada aparte", () => {
    expect(formatPeriodShort("2026-01-01", "Year")).toEqual({ label: "2026" });
  });
});
