import { describe, expect, it } from "vitest";
import { formatDaysUntil, getUpcomingUntil, type UpcomingPeriod } from "./upcomingPeriod";

describe("getUpcomingUntil", () => {
  it.each<[UpcomingPeriod, string]>([
    ["today", "2026-12-13"],
    ["next7", "2026-12-19"],
    ["next30", "2027-01-11"],
    ["next90", "2027-03-12"],
    ["next180", "2027-06-10"],
    ["next365", "2027-12-12"],
  ])("con %s cuenta los días desde hoy, incluido hoy, hasta %s", (period, expected) => {
    expect(getUpcomingUntil(period, "2026-12-13", null)).toBe(expected);
  });

  it("con personalizado usa la fecha elegida", () => {
    expect(getUpcomingUntil("custom", "2026-12-13", "2040-12-31")).toBe("2040-12-31");
  });

  it.each([null, "", "2026-12-12", "2026-02-30"])(
    "con personalizado sin fecha válida desde hoy (%s) usa hoy",
    (customTo) => {
      expect(getUpcomingUntil("custom", "2026-12-13", customTo)).toBe("2026-12-13");
    },
  );
});

describe("formatDaysUntil", () => {
  it.each([
    ["2026-12-13", "Hoy"],
    ["2026-12-14", "Mañana"],
    ["2026-12-20", "En 7 días"],
    ["2027-01-12", "En 30 días"],
    ["2026-12-12", "Ayer"],
    ["2026-12-10", "Hace 3 días"],
  ])("el vencimiento %s se muestra como %s", (dueDate, expected) => {
    expect(formatDaysUntil(dueDate, "2026-12-13")).toBe(expected);
  });
});
