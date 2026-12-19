import { describe, expect, it } from "vitest";
import type { OccurrenceStatus } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { formatOverdueCount, getOccurrenceBadge } from "./occurrenceBadges";

describe("getOccurrenceBadge", () => {
  it.each<[OccurrenceStatus, string, string]>([
    ["Pending", "2026-12-12", "Vencida"],
    ["Pending", "2026-12-13", "Pendiente"],
    ["Scheduled", "2026-12-13", "Programada"],
    ["Confirmed", "2026-12-01", "Confirmada"],
    ["Skipped", "2026-12-01", "Omitida"],
  ])("%s del %s se muestra como %s", (status, dueDate, expected) => {
    expect(getOccurrenceBadge(status, dueDate, "2026-12-13").label).toBe(expected);
  });

  it("la Vencida usa el rojo", () => {
    expect(getOccurrenceBadge("Pending", "2026-12-12", "2026-12-13").className).toContain("text-red-");
  });
});

describe("formatOverdueCount", () => {
  it.each([
    [1, "1 vencida"],
    [3, "3 vencidas"],
  ])("%i se muestra como %s", (count, expected) => {
    expect(formatOverdueCount(count)).toBe(expected);
  });
});
