import { describe, expect, it } from "vitest";
import { withIsIncome, type RecurringFilterValues } from "./recurringFilters";

const filters: RecurringFilterValues = { isIncome: false, accountId: 1, categoryId: 10, search: "net" };

describe("withIsIncome", () => {
  it.each([true, null])("cambiar el tipo a %s borra la categoría y conserva lo demás", (isIncome) => {
    expect(withIsIncome(filters, isIncome)).toEqual({ ...filters, isIncome, categoryId: null });
  });

  it("elegir el mismo tipo conserva la categoría", () => {
    expect(withIsIncome(filters, false)).toEqual(filters);
  });
});
