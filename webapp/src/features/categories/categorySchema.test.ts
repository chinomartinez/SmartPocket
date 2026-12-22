import { describe, expect, it } from "vitest";
import { categorySchema, type CategoryFormValues } from "./categorySchema";

const validExpense: CategoryFormValues = {
  name: "Comida",
  icon: { code: "food", colorHex: "#3B82F6" },
  isIncome: false,
};

function issueMessages(values: CategoryFormValues, path: string): string[] {
  const result = categorySchema.safeParse(values);
  if (result.success) return [];

  return result.error.issues.filter((issue) => issue.path.join(".") === path).map((issue) => issue.message);
}

describe("categorySchema", () => {
  it("acepta un ícono de la lista del tipo", () => {
    expect(categorySchema.safeParse(validExpense).success).toBe(true);
  });

  it("acepta 'others', que está en las dos listas", () => {
    const values = { ...validExpense, isIncome: true, icon: { ...validExpense.icon, code: "others" } };

    expect(categorySchema.safeParse(values).success).toBe(true);
  });

  it("rechaza un ícono del otro tipo", () => {
    const values = { ...validExpense, isIncome: true };

    expect(issueMessages(values, "icon.code")).toEqual(["Elegí un ícono de ingreso"]);
  });

  it("rechaza un ícono que no existe", () => {
    const values = { ...validExpense, icon: { ...validExpense.icon, code: "other" } };

    expect(issueMessages(values, "icon.code")).toEqual(["Elegí un ícono de gasto"]);
  });

  it("pide elegir el ícono y el color cuando están vacíos", () => {
    const values = { ...validExpense, icon: { code: "", colorHex: "" } };

    expect(issueMessages(values, "icon.code")).toEqual(["Elegí un ícono"]);
    expect(issueMessages(values, "icon.colorHex")).toContain("Elegí un color");
  });
});
