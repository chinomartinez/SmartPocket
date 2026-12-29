import { describe, expect, it } from "vitest";
import type { ReportGroup } from "@/api/services/reports/reportTypes";
import { readReportUrlState, writeReportUrlState } from "./reportUrlState";

describe("readReportUrlState", () => {
  it("sin parámetros empieza en Mes, con el período actual y el desglose de gastos", () => {
    expect(readReportUrlState(new URLSearchParams())).toEqual({
      grouping: "Month",
      period: null,
      isIncome: false,
      group: null,
    });
  });

  it("lee un mes", () => {
    expect(readReportUrlState(new URLSearchParams("periodo=2026-02"))).toMatchObject({
      grouping: "Month",
      period: "2026-02-01",
    });
  });

  it("lee un año", () => {
    expect(readReportUrlState(new URLSearchParams("agrupar=anio&periodo=2025"))).toMatchObject({
      grouping: "Year",
      period: "2025-01-01",
    });
  });

  it.each(["2026-13", "2026-00", "2026-2", "2026-02-01", "2026", "hola", ""])(
    "en Mes, un período inválido (%s) se reemplaza por el actual",
    (period) => {
      expect(readReportUrlState(new URLSearchParams({ periodo: period }))).toMatchObject({
        grouping: "Month",
        period: null,
      });
    },
  );

  it.each(["2026-02", "26", "hola", ""])(
    "en Año, un período inválido (%s) se reemplaza por el actual",
    (period) => {
      expect(
        readReportUrlState(new URLSearchParams({ agrupar: "anio", periodo: period })),
      ).toMatchObject({ grouping: "Year", period: null });
    },
  );

  it("una agrupación inválida se reemplaza por Mes", () => {
    expect(readReportUrlState(new URLSearchParams("agrupar=semana&periodo=2026-02"))).toMatchObject({
      grouping: "Month",
      period: "2026-02-01",
    });
  });

  it("lee el desglose de ingresos", () => {
    expect(readReportUrlState(new URLSearchParams("tipo=ingresos")).isIncome).toBe(true);
  });

  it.each(["gastos", "Ingresos", "true", ""])(
    "un tipo que no es ingresos (%s) se reemplaza por gastos",
    (tipo) => {
      expect(readReportUrlState(new URLSearchParams({ tipo })).isIncome).toBe(false);
    },
  );

  it.each([
    ["7", { kind: "Category", categoryId: 7 }],
    ["transferencias", { kind: "Transfers" }],
    ["tarjeta", { kind: "CreditCard" }],
  ])("lee la categoría elegida (%s)", (categoria, group) => {
    expect(readReportUrlState(new URLSearchParams({ categoria })).group).toEqual(group);
  });

  it.each(["0", "-7", "7.5", "7a", "Transferencias", "Supermercado", ""])(
    "una categoría inválida (%s) se reemplaza por todas",
    (categoria) => {
      expect(readReportUrlState(new URLSearchParams({ categoria })).group).toBeNull();
    },
  );
});

describe("writeReportUrlState", () => {
  it("escribe un mes, sin la agrupación inicial, y conserva los demás parámetros", () => {
    const params = writeReportUrlState(new URLSearchParams("otro=1&agrupar=anio"), {
      grouping: "Month",
      period: "2026-02-01",
      isIncome: false,
      group: null,
    });

    expect(params.toString()).toBe("otro=1&periodo=2026-02");
  });

  it("escribe un año", () => {
    const params = writeReportUrlState(new URLSearchParams(), {
      grouping: "Year",
      period: "2025-01-01",
      isIncome: false,
      group: null,
    });

    expect(params.toString()).toBe("agrupar=anio&periodo=2025");
  });

  it("escribe el desglose de ingresos", () => {
    const params = writeReportUrlState(new URLSearchParams(), {
      grouping: "Month",
      period: "2026-02-01",
      isIncome: true,
      group: null,
    });

    expect(params.toString()).toBe("periodo=2026-02&tipo=ingresos");
  });

  it.each<[ReportGroup, string]>([
    [{ kind: "Category", categoryId: 7 }, "categoria=7"],
    [{ kind: "Transfers" }, "categoria=transferencias"],
    [{ kind: "CreditCard" }, "categoria=tarjeta"],
  ])("escribe la categoría elegida (%o)", (group, expected) => {
    const params = writeReportUrlState(new URLSearchParams(), {
      grouping: "Month",
      period: null,
      isIncome: false,
      group,
    });

    expect(params.toString()).toBe(expected);
  });

  it("con los valores iniciales deja la URL sin parámetros", () => {
    const params = writeReportUrlState(new URLSearchParams("agrupar=anio&periodo=2025&tipo=ingresos&categoria=7"), {
      grouping: "Month",
      period: null,
      isIncome: false,
      group: null,
    });

    expect(params.toString()).toBe("");
  });
});
