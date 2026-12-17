import { describe, expect, it } from "vitest";
import type { OccurrenceStatus } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import {
  canConfirm,
  canEditTransaction,
  canSkip,
  canUndo,
  getAutoConfirmSeal,
  getOccurrenceBadge,
  getSkipConfirmationText,
  getSkipOverdueConfirmationText,
  getUndoConfirmationText,
  splitOverdue,
} from "./occurrenceStatus";

describe("getOccurrenceBadge", () => {
  it.each<[OccurrenceStatus, string, string]>([
    ["Pending", "2026-12-12", "Vencida"],
    ["Pending", "2026-12-13", "Pendiente"],
    ["Scheduled", "2026-12-13", "Programada"],
    ["Confirmed", "2026-12-01", "Confirmada"],
    ["Skipped", "2026-12-01", "Omitida"],
  ])("%s del %s se muestra como %s", (status, dueDate, expected) => {
    expect(getOccurrenceBadge(status, dueDate, "2026-12-13").label).toBe(expected);
  });

  it("la Vencida usa el rojo", () => {
    expect(getOccurrenceBadge("Pending", "2026-12-12", "2026-12-13").className).toContain("text-red-");
  });
});

describe("getAutoConfirmSeal", () => {
  it("una Confirmada automáticamente lleva el sello", () => {
    expect(
      getAutoConfirmSeal({ status: "Confirmed", confirmedBy: "Automatic", autoConfirmFailed: false })?.label,
    ).toBe("Confirmada automáticamente");
  });

  it("una Pendiente que no se pudo confirmar automáticamente lleva el sello", () => {
    expect(
      getAutoConfirmSeal({ status: "Pending", confirmedBy: null, autoConfirmFailed: true })?.label,
    ).toBe("No se pudo confirmar automáticamente");
  });

  it.each([
    { status: "Confirmed" as const, confirmedBy: "Manual" as const, autoConfirmFailed: false },
    { status: "Pending" as const, confirmedBy: null, autoConfirmFailed: false },
    { status: "Scheduled" as const, confirmedBy: null, autoConfirmFailed: false },
    { status: "Skipped" as const, confirmedBy: null, autoConfirmFailed: false },
  ])("$status confirmada por $confirmedBy no lleva sello", (occurrence) => {
    expect(getAutoConfirmSeal(occurrence)).toBeNull();
  });
});

describe("splitOverdue", () => {
  it("separa las Pendientes con fecha pasada de lo que viene desde hoy, en orden", () => {
    const occurrences = [
      { status: "Pending" as const, dueDate: "2026-11-16" },
      { status: "Pending" as const, dueDate: "2026-12-12" },
      { status: "Pending" as const, dueDate: "2026-12-13" },
      { status: "Scheduled" as const, dueDate: "2026-12-14" },
    ];

    const result = splitOverdue(occurrences, "2026-12-13");

    expect(result.overdue.map((x) => x.dueDate)).toEqual(["2026-11-16", "2026-12-12"]);
    expect(result.upcoming.map((x) => x.dueDate)).toEqual(["2026-12-13", "2026-12-14"]);
  });
});

describe("canConfirm", () => {
  it.each<[OccurrenceStatus, boolean]>([
    ["Scheduled", true],
    ["Pending", true],
    ["Confirmed", false],
    ["Skipped", true],
  ])("%s: %s", (status, expected) => {
    expect(canConfirm(status)).toBe(expected);
  });
});

describe("canSkip", () => {
  it.each<[OccurrenceStatus, boolean]>([
    ["Scheduled", true],
    ["Pending", true],
    ["Confirmed", true],
    ["Skipped", false],
  ])("%s: %s", (status, expected) => {
    expect(canSkip(status)).toBe(expected);
  });
});

describe("getSkipConfirmationText", () => {
  it("sin pago registrado, avisa que no se crea ninguna transacción", () => {
    expect(getSkipConfirmationText({ status: "Pending", dueDate: "2026-10-16", isIncome: false })).toEqual({
      title: "¿Omitir el vencimiento del 16/10?",
      description: "No se creará ninguna transacción.",
    });
  });

  it("una Confirmada de gasto avisa que se elimina el pago", () => {
    expect(getSkipConfirmationText({ status: "Confirmed", dueDate: "2026-10-16", isIncome: false })).toEqual({
      title: "¿Omitir el vencimiento del 16/10?",
      description: "Se eliminará el pago registrado y el saldo de la cuenta vuelve a como estaba.",
    });
  });

  it("una Confirmada de ingreso avisa que se elimina el cobro", () => {
    expect(
      getSkipConfirmationText({ status: "Confirmed", dueDate: "2026-10-16", isIncome: true }).description,
    ).toBe("Se eliminará el cobro registrado y el saldo de la cuenta vuelve a como estaba.");
  });
});

describe("canUndo", () => {
  it.each<[OccurrenceStatus, boolean]>([
    ["Scheduled", false],
    ["Pending", false],
    ["Confirmed", true],
    ["Skipped", true],
  ])("%s: %s", (status, expected) => {
    expect(canUndo(status)).toBe(expected);
  });
});

describe("getUndoConfirmationText", () => {
  const today = "2026-10-16";

  it.each<[string, Parameters<typeof getUndoConfirmationText>[0], string]>([
    [
      "una Omitida que ya venció vuelve a Pendiente",
      { status: "Skipped", dueDate: "2026-10-16", isIncome: false, disappearsOnUndo: false },
      "Vuelve a quedar pendiente.",
    ],
    [
      "una Confirmada de gasto que ya venció avisa que se elimina el pago",
      { status: "Confirmed", dueDate: "2026-10-16", isIncome: false, disappearsOnUndo: false },
      "Se eliminará el pago registrado y el saldo de la cuenta vuelve a como estaba. Vuelve a quedar pendiente.",
    ],
    [
      "una Confirmada de ingreso por adelantado avisa que se elimina el cobro",
      { status: "Confirmed", dueDate: "2026-10-17", isIncome: true, disappearsOnUndo: false },
      "Se eliminará el cobro registrado y el saldo de la cuenta vuelve a como estaba. Vuelve a quedar programada.",
    ],
    [
      "una Omitida por adelantado vuelve a Programada",
      { status: "Skipped", dueDate: "2026-10-17", isIncome: false, disappearsOnUndo: false },
      "Vuelve a quedar programada.",
    ],
    [
      "una fecha que la regla ya no genera avisa que desaparece",
      { status: "Skipped", dueDate: "2026-10-17", isIncome: false, disappearsOnUndo: true },
      "Esta fecha ya no está en la regla; al deshacer, desaparece.",
    ],
  ])("%s", (_, occurrence, expected) => {
    expect(getUndoConfirmationText(occurrence, today).description).toBe(expected);
  });

  it("el título lleva el día y el mes del vencimiento", () => {
    const occurrence = { status: "Skipped" as const, dueDate: "2026-10-17", isIncome: false, disappearsOnUndo: false };

    expect(getUndoConfirmationText(occurrence, today).title).toBe("¿Deshacer el vencimiento del 17/10?");
  });
});

describe("canEditTransaction", () => {
  it.each<[OccurrenceStatus, boolean]>([
    ["Scheduled", false],
    ["Pending", false],
    ["Confirmed", true],
    ["Skipped", false],
  ])("%s: %s", (status, expected) => {
    expect(canEditTransaction(status)).toBe(expected);
  });
});

describe("getSkipOverdueConfirmationText", () => {
  it("con una sola vencida, nombra su fecha", () => {
    expect(getSkipOverdueConfirmationText(["2026-12-05"])).toEqual({
      title: "¿Omitir la vencida?",
      description: "El vencimiento del 05/12 queda omitido. No se creará ninguna transacción.",
    });
  });

  it("con varias vencidas, nombra la cantidad y sus fechas", () => {
    expect(getSkipOverdueConfirmationText(["2026-10-05", "2026-11-05", "2026-12-05"])).toEqual({
      title: "¿Omitir las 3 vencidas?",
      description:
        "Los vencimientos del 05/10, 05/11 y 05/12 quedan omitidos. No se creará ninguna transacción.",
    });
  });

  it("con más de 5 vencidas, nombra solo la cantidad", () => {
    const dueDates = ["2026-07-05", "2026-08-05", "2026-09-05", "2026-10-05", "2026-11-05", "2026-12-05"];

    expect(getSkipOverdueConfirmationText(dueDates)).toEqual({
      title: "¿Omitir las 6 vencidas?",
      description: "Los 6 vencimientos quedan omitidos. No se creará ninguna transacción.",
    });
  });
});
