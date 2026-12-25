import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
  createRecurringTransactionSchema,
  recurringTransactionSchema,
  type RecurringTransactionFormValues,
} from "./recurringTransactionSchema";

const validValues: RecurringTransactionFormValues = {
  isIncome: false,
  description: "Alquiler",
  accountId: 1,
  categoryId: 2,
  plannedAmount: 150000,
  autoConfirm: false,
  frequency: "Monthly",
  interval: 1,
  daysOfWeek: [],
  daysOfMonth: [16],
  startDate: "2026-12-16",
  endType: "never",
  endDate: "",
  occurrenceCount: 1,
};

function issuePaths(values: Partial<RecurringTransactionFormValues>) {
  const result = recurringTransactionSchema.safeParse({ ...validValues, ...values });
  return result.error?.issues.map((issue) => issue.path.join(".")) ?? [];
}

describe("recurringTransactionSchema", () => {
  // Hoy es 2026-12-13
  beforeEach(() => {
    vi.useFakeTimers();
    // eslint-disable-next-line no-restricted-syntax -- fija el reloj local del test
    vi.setSystemTime(new Date(2026, 11, 13, 12, 0, 0));
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it("acepta una regla mensual válida", () => {
    // Act
    const result = recurringTransactionSchema.safeParse(validValues);

    // Assert
    expect(result.success).toBe(true);
  });

  it.each([
    ["vacía", ""],
    ["con espacios", "   "],
  ])("rechaza una descripción %s", (_label, description) => {
    // Act
    const result = recurringTransactionSchema.safeParse({
      ...validValues,
      description,
    });

    // Assert
    expect(result.success).toBe(false);
    expect(result.error?.issues[0]?.path).toEqual(["description"]);
  });

  it("rechaza una descripción de más de 300 caracteres", () => {
    // Act
    const result = recurringTransactionSchema.safeParse({
      ...validValues,
      description: "a".repeat(301),
    });

    // Assert
    expect(result.success).toBe(false);
    expect(result.error?.issues[0]?.path).toEqual(["description"]);
  });

  it.each([0, -1])("rechaza la cuenta %s", (accountId) => {
    // Act
    const result = recurringTransactionSchema.safeParse({
      ...validValues,
      accountId,
    });

    // Assert
    expect(result.success).toBe(false);
    expect(result.error?.issues[0]?.path).toEqual(["accountId"]);
  });

  it.each([0, -1])("rechaza la categoría %s", (categoryId) => {
    // Act
    const result = recurringTransactionSchema.safeParse({
      ...validValues,
      categoryId,
    });

    // Assert
    expect(result.success).toBe(false);
    expect(result.error?.issues[0]?.path).toEqual(["categoryId"]);
  });

  it.each([0, -100])("rechaza el monto %s", (plannedAmount) => {
    // Act
    const result = recurringTransactionSchema.safeParse({
      ...validValues,
      plannedAmount,
    });

    // Assert
    expect(result.success).toBe(false);
    expect(result.error?.issues[0]?.path).toEqual(["plannedAmount"]);
  });

  it.each(["", "16/12/2026", "2026-02-30", "2026-12-16T00:00:00", "2026-13-01"])(
    "rechaza \"Comienza el\" %s",
    (startDate) => {
      // Act
      const result = recurringTransactionSchema.safeParse({
        ...validValues,
        startDate,
      });

      // Assert
      expect(result.success).toBe(false);
      expect(result.error?.issues[0]?.path).toEqual(["startDate"]);
    },
  );

  it.each<[string, Partial<RecurringTransactionFormValues>]>([
    ["única", { frequency: "Once", daysOfMonth: [] }],
    ["diaria cada 10 días", { frequency: "Daily", interval: 10, daysOfMonth: [] }],
    [
      "semanal con varios días",
      { frequency: "Weekly", interval: 2, daysOfWeek: [1, 3, 5], daysOfMonth: [] },
    ],
    ["mensual el 1 y 15", { daysOfMonth: [1, 15], startDate: "2026-12-15" }],
    ["que comienza en un día no elegido", { daysOfMonth: [1, 15] }],
    ["semanal que comienza en un día no elegido", { frequency: "Weekly", daysOfWeek: [1, 5], daysOfMonth: [] }],
    ["que comienza hoy", { startDate: "2026-12-13" }],
    ["mensual el 31 en febrero", { daysOfMonth: [31], startDate: "2027-02-28" }],
    ["anual", { frequency: "Yearly", daysOfMonth: [] }],
    ["con fin por fecha igual al inicio", { endType: "date", endDate: "2026-12-16" }],
    ["con fin por cantidad", { endType: "count", occurrenceCount: 12 }],
  ])("acepta un patrón %s", (_label, values) => {
    // Act
    const paths = issuePaths(values);

    // Assert
    expect(paths).toEqual([]);
  });

  it.each([0, -1, 1.5, 100])("rechaza el intervalo %s", (interval) => {
    // Act
    const paths = issuePaths({ interval });

    // Assert
    expect(paths).toEqual(["interval"]);
  });

  it("rechaza una semanal sin días", () => {
    // Act
    const paths = issuePaths({ frequency: "Weekly", daysOfWeek: [], daysOfMonth: [] });

    // Assert
    expect(paths).toEqual(["daysOfWeek"]);
  });

  it("rechaza una mensual sin días", () => {
    // Act
    const paths = issuePaths({ daysOfMonth: [] });

    // Assert
    expect(paths).toEqual(["daysOfMonth"]);
  });

  it.each([0, 32])("rechaza el día del mes %s", (day) => {
    // Act
    const paths = issuePaths({ daysOfMonth: [16, day] });

    // Assert
    expect(paths).toContain("daysOfMonth.1");
  });

  it.each<[string, Partial<RecurringTransactionFormValues>, string]>([
    ["mensual", {}, '"Comienza el" no puede ser anterior a hoy'],
    ["única", { frequency: "Once", daysOfMonth: [] }, "La fecha no puede ser anterior a hoy"],
  ])("rechaza una %s que comienza antes de hoy", (_label, values, message) => {
    // Act
    const result = recurringTransactionSchema.safeParse({
      ...validValues,
      ...values,
      startDate: "2026-12-12",
    });

    // Assert
    expect(result.error?.issues.map((issue) => [issue.path.join("."), issue.message])).toEqual([
      ["startDate", message],
    ]);
  });

  it("rechaza \"Termina el\" anterior a \"Comienza el\"", () => {
    // Act
    const paths = issuePaths({ endType: "date", endDate: "2026-12-15" });

    // Assert
    expect(paths).toEqual(["endDate"]);
  });

  it.each(["", "2026-02-30"])("rechaza el fin por fecha %s", (endDate) => {
    // Act
    const paths = issuePaths({ endType: "date", endDate });

    // Assert
    expect(paths).toEqual(["endDate"]);
  });

  it.each([0, -1, 2.5, 1001])("rechaza el fin por cantidad %s", (occurrenceCount) => {
    // Act
    const paths = issuePaths({ endType: "count", occurrenceCount });

    // Assert
    expect(paths).toEqual(["occurrenceCount"]);
  });

  it("rechaza un fin en la frecuencia única", () => {
    // Act
    const paths = issuePaths({ frequency: "Once", daysOfMonth: [], endType: "count" });

    // Assert
    expect(paths).toEqual(["endType"]);
  });

  it("ignora el fin por fecha cuando el fin es por cantidad", () => {
    // Act
    const paths = issuePaths({ endType: "count", endDate: "inválida", occurrenceCount: 3 });

    // Assert
    expect(paths).toEqual([]);
  });
});

describe("createRecurringTransactionSchema al editar", () => {
  // Hoy es 2026-12-13; la regla comienza el 2026-09-09 y termina el 2026-11-30
  const editSchema = createRecurringTransactionSchema({
    startDate: "2026-09-09",
    endDate: "2026-11-30",
  });

  function editIssues(values: Partial<RecurringTransactionFormValues>) {
    const result = editSchema.safeParse({ ...validValues, ...values });
    return result.error?.issues.map((issue) => `${issue.path.join(".")}: ${issue.message}`) ?? [];
  }

  beforeEach(() => {
    vi.useFakeTimers();
    // eslint-disable-next-line no-restricted-syntax -- fija el reloj local del test
    vi.setSystemTime(new Date(2026, 11, 13, 12, 0, 0));
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it.each([
    ["la de la regla, aunque sea pasada", "2026-09-09"],
    ["hoy", "2026-12-13"],
    ["una fecha posterior", "2027-01-10"],
  ])("acepta \"Comienza el\" %s", (_label, startDate) => {
    // Act
    const issues = editIssues({ startDate });

    // Assert
    expect(issues).toEqual([]);
  });

  it("rechaza \"Comienza el\" pasado distinto del de la regla", () => {
    // Act
    const issues = editIssues({ startDate: "2026-10-01" });

    // Assert
    expect(issues).toEqual([
      'startDate: "Comienza el" solo puede quedar como estaba o ser hoy o una fecha posterior',
    ]);
  });

  it("rechaza \"Termina el\" pasado distinto del de la regla", () => {
    // Act
    const issues = editIssues({ startDate: "2026-09-09", endType: "date", endDate: "2026-12-12" });

    // Assert
    expect(issues).toEqual([
      'endDate: "Termina el" solo puede quedar como estaba o ser hoy o una fecha posterior',
    ]);
  });

  it("acepta \"Termina el\" de la regla, aunque sea pasado", () => {
    // Act
    const issues = editIssues({ startDate: "2026-09-09", endType: "date", endDate: "2026-11-30" });

    // Assert
    expect(issues).toEqual([]);
  });

  it("acepta \"Termina el\" hoy, aunque deje todo en el pasado", () => {
    // Act
    const issues = editIssues({ startDate: "2026-09-09", endType: "date", endDate: "2026-12-13" });

    // Assert
    expect(issues).toEqual([]);
  });
});
