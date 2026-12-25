import { describe, expect, it } from "vitest";
import { canCancelRule, getCancelRuleConfirmationText } from "./ruleStatus";

describe("canCancelRule", () => {
  it.each([
    ["Active", true],
    ["Finished", false],
    ["Cancelled", false],
  ] as const)("con estado %s devuelve %s", (status, expected) => {
    expect(canCancelRule({ status })).toBe(expected);
  });
});

describe("getCancelRuleConfirmationText", () => {
  it("nombra la regla en el título y explica qué pasa", () => {
    // Act
    const result = getCancelRuleConfirmationText("Netflix");

    // Assert
    expect(result).toEqual({
      title: "¿Cancelar Netflix?",
      description:
        "No se van a generar vencimientos después de hoy. Lo ya registrado queda como está, y las " +
        "vencidas se pueden seguir resolviendo. Para volver a activarla, editala.",
    });
  });
});
