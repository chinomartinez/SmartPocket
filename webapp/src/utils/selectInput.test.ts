import { describe, expect, it, vi } from "vitest";
import { handleIdSelectChange } from "./selectInput";

describe("handleIdSelectChange", () => {
  it("pasa el id elegido como número", () => {
    const onChange = vi.fn();

    handleIdSelectChange("12", onChange);

    expect(onChange).toHaveBeenCalledExactlyOnceWith(12);
  });

  it("ignora el cambio vacío, que borraría el valor cargado", () => {
    const onChange = vi.fn();

    handleIdSelectChange("", onChange);

    expect(onChange).not.toHaveBeenCalled();
  });
});
