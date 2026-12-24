import { describe, expect, it } from "vitest";
import { getLinkedStatement } from "./statementLink";

describe("getLinkedStatement", () => {
  it("lee la tarjeta y el resumen de la URL", () => {
    expect(getLinkedStatement(new URLSearchParams("tarjeta=4&resumen=31"))).toEqual({
      creditCardId: 4,
      statementId: 31,
    });
  });

  it.each([
    "",
    "tarjeta=4",
    "resumen=31",
    "tarjeta=&resumen=31",
    "tarjeta=4&resumen=hola",
    "tarjeta=0&resumen=31",
    "tarjeta=4&resumen=-3",
    "tarjeta=4&resumen=1.5",
  ])("sin los dos ids válidos (%s) devuelve null", (search) => {
    expect(getLinkedStatement(new URLSearchParams(search))).toBeNull();
  });
});
