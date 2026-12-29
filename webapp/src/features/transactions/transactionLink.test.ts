import { describe, expect, it } from "vitest";
import { getManualTransactionPath } from "@/router/routes";
import { getLinkedTransactionId } from "./transactionLink";

describe("getManualTransactionPath", () => {
  it("va a Transacciones, con el id de la transacción", () => {
    expect(getManualTransactionPath(15)).toBe("/transactions?transaccion=15");
  });
});

describe("getLinkedTransactionId", () => {
  it("lee el id de la transacción de la URL, junto a la búsqueda y el orden", () => {
    const searchParams = new URLSearchParams("buscar=super&orden=amount-desc&transaccion=15");

    expect(getLinkedTransactionId(searchParams)).toBe(15);
  });

  it.each([
    "",
    "transaccion=",
    "transaccion=hola",
    "transaccion=0",
    "transaccion=-3",
    "transaccion=1.5",
    "transaccion=1e2",
    "transaccion=12abc",
  ])("sin un id válido (%s) devuelve null", (search) => {
    expect(getLinkedTransactionId(new URLSearchParams(search))).toBeNull();
  });
});
