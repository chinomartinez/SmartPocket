import { describe, expect, it } from "vitest";
import { formatAmountText, formatTypedAmount, parseAmountText } from "./amountInput";

/** Escribe de a un carácter, como en el teclado */
function type(keys: string, allowNegative = false): string {
  return [...keys].reduce((text, key) => {
    const typed = text + key;
    return formatTypedAmount(text, typed, typed.length, allowNegative).text;
  }, "");
}

describe("formatAmountText", () => {
  it.each([
    [1234, "1.234"],
    [1234567.5, "1.234.567,50"],
    [0.05, "0,05"],
    [-1500, "-1.500"],
    [0.1 + 0.2, "0,30"],
    [0, "0"],
    [undefined, ""],
  ])("formatea %s como %s", (value, expected) => {
    expect(formatAmountText(value)).toBe(expected);
  });

  it("puede mostrar vacío el cero inicial", () => {
    expect(formatAmountText(0, true)).toBe("");
  });
});

describe("parseAmountText", () => {
  it.each([
    ["1.234,50", 1234.5],
    ["1.234", 1234],
    ["12,", 12],
    ["-1.500,25", -1500.25],
    ["", undefined],
    ["-", undefined],
  ])("lee %s como %s", (text, expected) => {
    expect(parseAmountText(text)).toBe(expected);
  });
});

describe("formatTypedAmount", () => {
  it.each([
    ["1234567", "1.234.567"],
    ["1234,5", "1.234,5"],
    ["1234.56", "1.234,56"],
    ["1234,567", "1.234,56"],
    ["1,2,3", "1,23"],
    [".5", "0,5"],
    ["0050", "50"],
    ["12a3", "123"],
    ["-12", "12"],
  ])("al escribir %s queda %s", (keys, expected) => {
    expect(type(keys)).toBe(expected);
  });

  it("acepta el signo menos solo si se permite", () => {
    expect(type("-1500", true)).toBe("-1.500");
  });

  it.each([
    ["1234.56", "1.234,56"],
    ["1.234,56", "1.234,56"],
    ["1,234.56", "1.234,56"],
    ["1.234", "1.234"],
    ["1.234.567", "1.234.567"],
    ["$ 1.234,50", "1.234,50"],
  ])("al pegar %s queda %s", (pasted, expected) => {
    expect(formatTypedAmount("", pasted, pasted.length).text).toBe(expected);
  });

  it("al borrar un dígito no toma el separador de miles como decimal", () => {
    expect(formatTypedAmount("1.234", "1.23", 4)).toEqual({ text: "123", caret: 3 });
  });

  it("al borrar el separador de miles mueve el cursor antes del punto", () => {
    expect(formatTypedAmount("1.234", "1234", 1)).toEqual({ text: "1.234", caret: 1 });
  });

  it("conserva el lugar del cursor al escribir en el medio", () => {
    // 1.2|34 + 9
    expect(formatTypedAmount("1.234", "1.2934", 4)).toEqual({ text: "12.934", caret: 4 });
    // 1|11 + 1: el carácter nuevo es igual al que sigue
    expect(formatTypedAmount("111", "1111", 2)).toEqual({ text: "1.111", caret: 3 });
  });

  it("pone la coma decimal al escribir un punto en el medio", () => {
    expect(formatTypedAmount("1.234", "1.2.34", 4)).toEqual({ text: "12,34", caret: 3 });
  });
});
