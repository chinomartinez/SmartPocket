import { describe, expect, it } from "vitest";
import { getLinkedTransferId } from "./transferLink";

describe("getLinkedTransferId", () => {
  it("lee el id de la transferencia de la URL", () => {
    expect(getLinkedTransferId(new URLSearchParams("transferencia=12"))).toBe(12);
  });

  it.each([
    "",
    "transferencia=",
    "transferencia=hola",
    "transferencia=0",
    "transferencia=-3",
    "transferencia=1.5",
    "transferencia=1e2",
    "transferencia=12abc",
  ])("sin un id válido (%s) devuelve null", (search) => {
    expect(getLinkedTransferId(new URLSearchParams(search))).toBeNull();
  });
});
