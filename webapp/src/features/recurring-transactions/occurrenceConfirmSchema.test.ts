import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
  occurrenceConfirmSchema,
  type OccurrenceConfirmFormValues,
} from "./occurrenceConfirmSchema";

const validValues: OccurrenceConfirmFormValues = {
  amount: 150000,
  paymentDate: "2026-12-13",
  accountId: 1,
  categoryId: 2,
  description: "Alquiler",
};

/** Campos con error, sin repetir: un campo puede tener más de un aviso */
function issuePaths(values: Partial<OccurrenceConfirmFormValues>) {
  const result = occurrenceConfirmSchema.safeParse({ ...validValues, ...values });
  return [...new Set(result.error?.issues.map((issue) => issue.path.join(".")) ?? [])];
}

describe("occurrenceConfirmSchema", () => {
  // Hoy es 2026-12-13
  beforeEach(() => {
    vi.useFakeTimers();
    // eslint-disable-next-line no-restricted-syntax -- fija el reloj local del test
    vi.setSystemTime(new Date(2026, 11, 13, 12, 0, 0));
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it("acepta un pago con fecha de hoy", () => {
    expect(issuePaths({})).toEqual([]);
  });

  it("acepta una fecha de pago pasada", () => {
    expect(issuePaths({ paymentDate: "2026-11-30" })).toEqual([]);
  });

  it.each([
    ["monto cero", { amount: 0 }, "amount"],
    ["monto negativo", { amount: -1 }, "amount"],
    ["fecha de pago mañana", { paymentDate: "2026-12-14" }, "paymentDate"],
    ["fecha de pago vacía", { paymentDate: "" }, "paymentDate"],
    ["sin cuenta", { accountId: 0 }, "accountId"],
    ["sin categoría", { categoryId: 0 }, "categoryId"],
    ["descripción vacía", { description: "   " }, "description"],
    ["descripción de 301 caracteres", { description: "a".repeat(301) }, "description"],
  ])("rechaza %s", (_, values, path) => {
    expect(issuePaths(values)).toEqual([path]);
  });

  it("quita los espacios de los extremos de la descripción", () => {
    const result = occurrenceConfirmSchema.parse({ ...validValues, description: "  Alquiler  " });

    expect(result.description).toBe("Alquiler");
  });
});
