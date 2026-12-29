import { describe, expect, it } from "vitest";
import { readTemporaryFilters, writeTemporaryFilters } from "./transactionFilterParams";

describe("readTemporaryFilters", () => {
  it("lee la búsqueda y el orden de la URL", () => {
    expect(
      readTemporaryFilters(new URLSearchParams("buscar=caf%C3%A9+con+leche&orden=amount-desc")),
    ).toEqual({ search: "café con leche", orderBy: "amount-desc" });
  });

  it.each(["", "orden=hola"])("sin búsqueda ni un orden válido (%s) usa los valores por defecto", (search) => {
    expect(readTemporaryFilters(new URLSearchParams(search))).toEqual({
      search: "",
      orderBy: "date-desc",
    });
  });
});

describe("writeTemporaryFilters", () => {
  it("escribe la búsqueda y el orden, y conserva los demás parámetros", () => {
    const params = writeTemporaryFilters(new URLSearchParams("otro=1"), {
      search: "netflix",
      orderBy: "date-asc",
    });

    expect(params.toString()).toBe("otro=1&buscar=netflix&orden=date-asc");
  });

  it("quita de la URL los valores por defecto", () => {
    const params = writeTemporaryFilters(new URLSearchParams("buscar=netflix&orden=date-asc"), {
      search: "",
      orderBy: "date-desc",
    });

    expect(params.toString()).toBe("");
  });
});
