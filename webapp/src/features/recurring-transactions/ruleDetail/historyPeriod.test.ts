import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { getHistoryRange, HISTORY_PERIOD_OPTIONS } from "./historyPeriod";

describe("getHistoryRange", () => {
  beforeEach(() => {
    vi.useFakeTimers();
    // Hoy: jueves 17/12/2026
    // eslint-disable-next-line no-restricted-syntax -- fija el reloj local del test
    vi.setSystemTime(new Date(2026, 11, 17, 12, 0, 0));
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it.each([
    ["week", { from: "2026-12-14", to: "2026-12-20" }],
    ["month", { from: "2026-12-01", to: "2026-12-31" }],
    ["year", { from: "2026-01-01", to: "2026-12-31" }],
  ] as const)("%s se calcula igual que en Transacciones", (period, expected) => {
    expect(getHistoryRange(period, null)).toEqual(expected);
  });

  it("Personalizado usa el rango elegido", () => {
    expect(getHistoryRange("custom", { from: "2025-01-01", to: "2025-06-30" })).toEqual({
      from: "2025-01-01",
      to: "2025-06-30",
    });
  });

  it("Personalizado con las fechas al revés las da vuelta", () => {
    expect(getHistoryRange("custom", { from: "2025-06-30", to: "2025-01-01" })).toEqual({
      from: "2025-01-01",
      to: "2025-06-30",
    });
  });

  it("Personalizado sin un rango válido usa el mes actual", () => {
    expect(getHistoryRange("custom", { from: "", to: "2025-06-30" })).toEqual({
      from: "2026-12-01",
      to: "2026-12-31",
    });
  });
});

describe("HISTORY_PERIOD_OPTIONS", () => {
  it("no tiene \"Hoy\": el historial termina ayer", () => {
    expect(HISTORY_PERIOD_OPTIONS.map((option) => option.label)).toEqual([
      "Semana",
      "Mes",
      "Año",
      "Personalizado",
    ]);
  });
});
