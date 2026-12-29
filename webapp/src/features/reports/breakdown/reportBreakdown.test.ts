import { describe, expect, it } from "vitest";
import type { ReportBreakdownGroupDTO } from "@/api/services/reports/reportTypes";
import { formatPercent } from "@/utils/formatters";
import { findGroupDisplay, getBreakdownRows } from "./reportBreakdown";

const normalizeSpaces = (value: string) => value.replace(/\u00a0/g, " ");

const creditCard: ReportBreakdownGroupDTO = { kind: "CreditCard", amount: 50_000 };
const transfers: ReportBreakdownGroupDTO = { kind: "Transfers", amount: 40_000 };
const market: ReportBreakdownGroupDTO = {
  kind: "Category",
  category: { id: 7, name: "Supermercado", icon: { code: "cart", colorHex: "#22C55E" } },
  amount: 26_000,
};

describe("getBreakdownRows", () => {
  it("cada fila lleva su porcentaje sobre el total, en el orden recibido", () => {
    const rows = getBreakdownRows([creditCard, transfers, market]);

    expect(
      rows.map(({ title, amount, ratio }) => [
        title,
        amount,
        normalizeSpaces(formatPercent(ratio)),
      ]),
    ).toEqual([
      ["Tarjeta de crédito", 50_000, "43,1 %"],
      ["Transferencias", 40_000, "34,5 %"],
      ["Supermercado", 26_000, "22,4 %"],
    ]);
  });

  it("una categoría usa su ícono, y los otros grupos, el de sus transacciones", () => {
    const rows = getBreakdownRows([creditCard, transfers, market]);

    expect(rows.map((row) => row.icon)).toEqual([
      { code: "credit-card", colorHex: "#3b82f6" },
      { code: "transfer", colorHex: "#8b5cf6" },
      { code: "cart", colorHex: "#22C55E" },
    ]);
  });

  it("un solo grupo es el 100 %", () => {
    const [row] = getBreakdownRows([market]);

    expect(normalizeSpaces(formatPercent(row.ratio))).toBe("100,0 %");
  });

  it("identifica a cada fila por su clase y, si es una categoría, su id", () => {
    const rows = getBreakdownRows([creditCard, transfers, market]);

    expect(rows.map((row) => row.key)).toEqual(["CreditCard", "Transfers", "Category-7"]);
  });

  it("cada fila lleva su grupo, para elegirlo", () => {
    const rows = getBreakdownRows([creditCard, transfers, market]);

    expect(rows.map((row) => row.group)).toEqual([
      { kind: "CreditCard" },
      { kind: "Transfers" },
      { kind: "Category", categoryId: 7 },
    ]);
  });

  it("sin grupos no hay filas", () => {
    expect(getBreakdownRows([])).toEqual([]);
  });
});

describe("findGroupDisplay", () => {
  const categories = [
    { id: 3, name: "Ocio", icon: { code: "game", colorHex: "#EAB308" } },
    { id: 7, name: "Supermercado", icon: { code: "cart", colorHex: "#22C55E" } },
  ];

  it("una categoría usa su nombre y su ícono", () => {
    expect(findGroupDisplay({ kind: "Category", categoryId: 7 }, categories)).toEqual({
      title: "Supermercado",
      icon: { code: "cart", colorHex: "#22C55E" },
    });
  });

  it("una categoría que no existe no tiene", () => {
    expect(findGroupDisplay({ kind: "Category", categoryId: 99 }, categories)).toBeUndefined();
  });

  it.each([
    ["Transfers", "Transferencias", "transfer"],
    ["CreditCard", "Tarjeta de crédito", "credit-card"],
  ] as const)("%s no depende de las categorías", (kind, title, code) => {
    const display = findGroupDisplay({ kind }, undefined);

    expect([display?.title, display?.icon.code]).toEqual([title, code]);
  });
});
