import { describe, expect, it } from "vitest";
import { getDeleteRuleConfirmLabel, getDeleteRuleText } from "./ruleDelete";

describe("getDeleteRuleText", () => {
  it("sin pagos es una confirmación simple, sin opciones", () => {
    // Act
    const result = getDeleteRuleText({
      description: "Netflix",
      isIncome: false,
      status: "Active",
      registeredPaymentCount: 0,
    });

    // Assert
    expect(result).toEqual({
      title: "¿Eliminar Netflix?",
      description: "Se eliminan la regla y sus vencimientos pendientes. No se puede deshacer.",
      options: [],
    });
  });

  it("con pagos en una regla Activa ofrece conservarlos, eliminarlos o cancelar la regla", () => {
    // Act
    const result = getDeleteRuleText({
      description: "Netflix",
      isIncome: false,
      status: "Active",
      registeredPaymentCount: 6,
    });

    // Assert
    expect(result).toEqual({
      title: "¿Eliminar Netflix?",
      description: "Esta regla tiene 6 pagos registrados. Si solo querés que no vengan más, cancelala.",
      options: [
        {
          value: "keep",
          label: "Conservar los pagos",
          description: "Quedan como transacciones normales y se editan desde Transacciones.",
        },
        {
          value: "delete",
          label: "Eliminar también los pagos",
          description: "Los saldos de las cuentas cambian.",
        },
        { value: "cancel", label: "Cancelar la regla en lugar de eliminarla" },
      ],
    });
  });

  it.each(["Finished", "Cancelled"] as const)(
    "con pagos en una regla %s no ofrece cancelarla",
    (status) => {
      // Act
      const result = getDeleteRuleText({
        description: "Cuotas del auto",
        isIncome: false,
        status,
        registeredPaymentCount: 12,
      });

      // Assert
      expect(result.description).toBe("Esta regla tiene 12 pagos registrados.");
      expect(result.options.map((x) => x.value)).toEqual(["keep", "delete"]);
    },
  );

  it("en un ingreso habla de cobros, y en singular con uno solo", () => {
    // Act
    const result = getDeleteRuleText({
      description: "Sueldo",
      isIncome: true,
      status: "Finished",
      registeredPaymentCount: 1,
    });

    // Assert
    expect(result.description).toBe("Esta regla tiene 1 cobro registrado.");
    expect(result.options.map((x) => x.label)).toEqual([
      "Conservar los cobros",
      "Eliminar también los cobros",
    ]);
  });
});

describe("getDeleteRuleConfirmLabel", () => {
  it.each([
    ["keep", "Eliminar"],
    ["delete", "Eliminar"],
    ["cancel", "Cancelar regla"],
  ] as const)("con %s dice %s", (choice, expected) => {
    // Act
    const result = getDeleteRuleConfirmLabel(choice);

    // Assert
    expect(result).toBe(expected);
  });
});
