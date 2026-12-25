import { describe, expect, it } from "vitest";
import { getLinkedDueDate } from "./occurrenceLink";

describe("getLinkedDueDate", () => {
  it("lee el vencimiento de la URL", () => {
    expect(getLinkedDueDate(new URLSearchParams("vencimiento=2026-12-05"))).toBe("2026-12-05");
  });

  it.each(["", "vencimiento=", "vencimiento=hola", "vencimiento=2026-02-30", "vencimiento=5/12/2026"])(
    "sin un vencimiento válido (%s) devuelve null",
    (search) => {
      expect(getLinkedDueDate(new URLSearchParams(search))).toBeNull();
    },
  );
});
