import { describe, expect, it } from "vitest";
import type { RecurrencePatternRequest } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import {
  describeRecurrence,
  getWeekDay,
  includesFirstDueDate,
  toRecurrencePatternRequest,
} from "./recurrencePattern";
import type { RecurrencePatternFormValues } from "./recurringTransactionSchema";

const monthlyValues: RecurrencePatternFormValues = {
  frequency: "Monthly",
  interval: 1,
  daysOfWeek: [],
  daysOfMonth: [16],
  firstDueDate: "2026-12-16",
  endType: "never",
  endDate: "",
  occurrenceCount: 1,
};

describe("getWeekDay", () => {
  it.each([
    ["2026-12-13", 0],
    ["2026-12-14", 1],
    ["2026-12-16", 3],
    ["2026-12-19", 6],
  ])("devuelve el día de la semana de %s sin depender de la zona horaria", (date, expected) => {
    // Act
    const result = getWeekDay(date);

    // Assert
    expect(result).toBe(expected);
  });
});

describe("includesFirstDueDate", () => {
  it.each([
    ["2026-12-15", true],
    ["2026-12-14", false],
    ["2027-02-28", true],
    ["2027-04-30", true],
    ["2027-03-30", false],
  ])("en mensual [15, 31] el %s es %s", (firstDueDate, expected) => {
    // Act
    const result = includesFirstDueDate({
      ...monthlyValues,
      daysOfMonth: [15, 31],
      firstDueDate,
    });

    // Assert
    expect(result).toBe(expected);
  });

  it.each([
    ["2026-12-16", true],
    ["2026-12-17", false],
  ])("en semanal lunes y miércoles el %s es %s", (firstDueDate, expected) => {
    // Act
    const result = includesFirstDueDate({
      ...monthlyValues,
      frequency: "Weekly",
      daysOfWeek: [1, 3],
      daysOfMonth: [],
      firstDueDate,
    });

    // Assert
    expect(result).toBe(expected);
  });
});

describe("toRecurrencePatternRequest", () => {
  it("envía solo los días de la frecuencia y el fin elegido", () => {
    // Act
    const result = toRecurrencePatternRequest({
      ...monthlyValues,
      daysOfWeek: [3],
      daysOfMonth: [31, 16, 16],
      endType: "count",
      endDate: "2027-01-01",
      occurrenceCount: 6,
    });

    // Assert
    expect(result).toEqual<RecurrencePatternRequest>({
      frequency: "Monthly",
      interval: 1,
      daysOfWeek: [],
      daysOfMonth: [16, 31],
      firstDueDate: "2026-12-16",
      endDate: null,
      occurrenceCount: 6,
    });
  });

  it("en la frecuencia única descarta intervalo, días y fin", () => {
    // Act
    const result = toRecurrencePatternRequest({
      ...monthlyValues,
      frequency: "Once",
      interval: 3,
      endType: "date",
      endDate: "2027-01-01",
    });

    // Assert
    expect(result).toEqual<RecurrencePatternRequest>({
      frequency: "Once",
      interval: 1,
      daysOfWeek: [],
      daysOfMonth: [],
      firstDueDate: "2026-12-16",
      endDate: null,
      occurrenceCount: null,
    });
  });

  it("ordena los días de la semana de lunes a domingo", () => {
    // Act
    const result = toRecurrencePatternRequest({
      ...monthlyValues,
      frequency: "Weekly",
      daysOfWeek: [0, 5, 1],
      endType: "date",
      endDate: "2027-01-01",
    });

    // Assert
    expect(result.daysOfWeek).toEqual([1, 5, 0]);
    expect(result.endDate).toBe("2027-01-01");
    expect(result.occurrenceCount).toBeNull();
  });
});

describe("describeRecurrence", () => {
  const base: RecurrencePatternRequest = {
    frequency: "Monthly",
    interval: 1,
    daysOfWeek: [],
    daysOfMonth: [16],
    firstDueDate: "2026-12-16",
    endDate: null,
    occurrenceCount: null,
  };

  it.each<[Partial<RecurrencePatternRequest>, string]>([
    [{ frequency: "Once" }, "Única vez"],
    [{ frequency: "Daily" }, "Todos los días"],
    [{ frequency: "Daily", interval: 10 }, "Cada 10 días"],
    [{ frequency: "Weekly", daysOfWeek: [1, 3, 5] }, "Todas las semanas: lun, mié, vie"],
    [{ frequency: "Weekly", interval: 2, daysOfWeek: [0, 1] }, "Cada 2 semanas: lun, dom"],
    [{}, "Todos los meses el 16"],
    [{ daysOfMonth: [1, 15] }, "Todos los meses el 1 y 15"],
    [{ interval: 3, daysOfMonth: [1, 10, 20] }, "Cada 3 meses el 1, 10 y 20"],
    [{ frequency: "Yearly" }, "Todos los años el 16/12"],
    [{ frequency: "Yearly", interval: 2 }, "Cada 2 años el 16/12"],
    [{ occurrenceCount: 6 }, "Todos los meses el 16 · 6 veces"],
    [{ occurrenceCount: 1 }, "Todos los meses el 16 · 1 vez"],
    [{ endDate: "2027-06-16" }, "Todos los meses el 16 · hasta el 16/06/2027"],
  ])("describe %o como %s", (pattern, expected) => {
    // Act
    const result = describeRecurrence({ ...base, ...pattern });

    // Assert
    expect(result).toBe(expected);
  });
});
