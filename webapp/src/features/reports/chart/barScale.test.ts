import { describe, expect, it } from "vitest";
import { getNextScale, getScaleMax, getVisibleColumns } from "./barScale";

describe("getVisibleColumns", () => {
  // 20 columnas de 60 px, 5 a la vista
  const chart = { viewportWidth: 300, columnWidth: 60, count: 20 };

  it.each([
    ["al principio", 0, 0],
    ["al final", 900, 15],
    ["a mitad de camino entre dos columnas", 330, 5.5],
  ])("%s", (_, scrollLeft, start) => {
    expect(getVisibleColumns({ ...chart, scrollLeft })).toEqual({
      start,
      count: 5,
    });
  });

  it("con menos columnas de las que entran, están todas a la vista", () => {
    expect(getVisibleColumns({ ...chart, count: 3, scrollLeft: 0 })).toEqual({
      start: 0,
      count: 3,
    });
  });

  it("si el gráfico todavía no tiene ancho, cuenta todas", () => {
    expect(
      getVisibleColumns({
        viewportWidth: 0,
        columnWidth: 0,
        count: 20,
        scrollLeft: 0,
      }),
    ).toEqual({ start: 0, count: 20 });
  });
});

describe("getScaleMax", () => {
  // Doce meses parejos y un pico en el último
  const withPeak = [...Array.from({ length: 12 }, () => [100, 80]), [900, 1000]];

  it("usa el valor más alto de los períodos a la vista, sea de la serie que sea", () => {
    expect(getScaleMax(withPeak, { start: 8, count: 5 })).toBe(1000);
  });

  it("en el celular, un pico que sale de la vista pesa la mitad cada 6 columnas", () => {
    expect(getScaleMax(withPeak, { start: 2, count: 5 })).toBeCloseTo(500);
  });

  it("en escritorio, un pico que sale de la vista pesa la mitad cada 10 columnas", () => {
    const long = [...Array.from({ length: 30 }, () => [100, 80]), [900, 1000]];

    expect(getScaleMax(long, { start: 9, count: 12 })).toBeCloseTo(500);
  });

  it("al deslizar una columna no salta: cambia menos de un 12 %", () => {
    const scale = getScaleMax(withPeak, { start: 7, count: 5 });

    expect(scale).toBeLessThan(1000);
    expect(scale).toBeGreaterThan(880);
  });

  it("también pesa lo que quedó antes de lo que se ve", () => {
    const peakFirst = [...withPeak].reverse();

    expect(getScaleMax(peakFirst, { start: 6, count: 5 })).toBeCloseTo(500);
  });

  it("lejos del pico manda lo que está a la vista", () => {
    const old = [...Array.from({ length: 36 }, () => [100, 80]), [900, 1000]];

    expect(getScaleMax(old, { start: 0, count: 5 })).toBe(100);
  });

  it("con todos en cero es cero", () => {
    expect(
      getScaleMax(
        [
          [0, 0],
          [0, 0],
        ],
        { start: 0, count: 2 },
      ),
    ).toBe(0);
  });
});

describe("getNextScale", () => {
  it("se acerca al valor sin pasarse, tanto al crecer como al achicarse", () => {
    const up = getNextScale(100, 400, 50);
    const down = getNextScale(400, 100, 50);

    expect(up).toBeGreaterThan(100);
    expect(up).toBeLessThan(400);
    // Avanzan en la misma proporción
    expect(up / 100).toBeCloseTo(400 / down);
  });

  it("cuando la diferencia no se nota, queda en el valor", () => {
    expect(getNextScale(400.1, 400, 16)).toBe(400);
  });

  it.each([
    ["sin escala anterior", 0, 400],
    ["hacia cero", 400, 0],
  ])("%s va directo", (_, current, target) => {
    expect(getNextScale(current, target, 16)).toBe(target);
  });
});
