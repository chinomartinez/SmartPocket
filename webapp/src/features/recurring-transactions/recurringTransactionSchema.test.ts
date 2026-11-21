import { describe, expect, it } from "vitest";
import { recurringTransactionSchema } from "./recurringTransactionSchema";

const validValues = {
  isIncome: false,
  description: "Alquiler",
  accountId: 1,
  categoryId: 2,
  plannedAmount: 150000,
  firstDueDate: "2026-12-16",
};

describe("recurringTransactionSchema", () => {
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
    "rechaza el primer vencimiento %s",
    (firstDueDate) => {
      // Act
      const result = recurringTransactionSchema.safeParse({
        ...validValues,
        firstDueDate,
      });

      // Assert
      expect(result.success).toBe(false);
      expect(result.error?.issues[0]?.path).toEqual(["firstDueDate"]);
    },
  );
});
