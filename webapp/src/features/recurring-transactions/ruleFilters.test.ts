import { describe, expect, it } from "vitest";
import type { RecurringTransactionGetDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { filterRules, NO_RULE_FILTERS, type RuleFilters } from "./ruleFilters";

function rule(overrides: Partial<RecurringTransactionGetDTO>): RecurringTransactionGetDTO {
  return {
    id: 1,
    description: "Netflix",
    isIncome: false,
    plannedAmount: 9000,
    frequency: "Monthly",
    interval: 1,
    daysOfWeek: [],
    daysOfMonth: [16],
    startDate: "2026-08-10",
    endDate: null,
    occurrenceCount: null,
    status: "Active",
    cancelledOn: null,
    nextOccurrenceDate: "2026-12-16",
    overdueCount: 0,
    currency: { code: "ARS", name: "Peso argentino", symbol: "$" },
    account: { id: 1, name: "Caja", icon: { code: "wallet", colorHex: "#FFFFFF" } },
    category: { id: 10, name: "Suscripciones", icon: { code: "tv", colorHex: "#FFFFFF" } },
    ...overrides,
  };
}

const rules = [
  rule({ id: 1, description: "Netflix" }),
  rule({ id: 2, description: "Netflix viejo", status: "Finished", nextOccurrenceDate: null }),
  rule({
    id: 3,
    description: "Sueldo",
    isIncome: true,
    account: { id: 2, name: "Banco", icon: { code: "bank", colorHex: "#FFFFFF" } },
    category: { id: 20, name: "Sueldo", icon: { code: "cash", colorHex: "#FFFFFF" } },
  }),
  rule({ id: 4, description: "Alquiler", category: { id: 11, name: "Hogar", icon: { code: "home", colorHex: "#FFFFFF" } } }),
  rule({ id: 5, description: "Gimnasio", status: "Cancelled", cancelledOn: "2026-12-10", nextOccurrenceDate: null }),
];

function ids(filters: Partial<RuleFilters>): number[] {
  return filterRules(rules, { ...NO_RULE_FILTERS, ...filters }).map((x) => x.id);
}

describe("filterRules", () => {
  it("sin filtros devuelve todas las reglas, en el mismo orden", () => {
    expect(ids({})).toEqual([1, 2, 3, 4, 5]);
  });

  it.each<[Partial<RuleFilters>, number[]]>([
    [{ status: "Finished" }, [2]],
    [{ status: "Active" }, [1, 3, 4]],
    [{ status: "Cancelled" }, [5]],
    [{ isIncome: true }, [3]],
    [{ isIncome: false }, [1, 2, 4, 5]],
    [{ accountId: 2 }, [3]],
    [{ categoryId: 11 }, [4]],
  ])("con %o devuelve %o", (filters, expected) => {
    expect(ids(filters)).toEqual(expected);
  });

  it("busca en la descripción sin distinguir mayúsculas y sin espacios de más", () => {
    expect(ids({ search: "  NET " })).toEqual([1, 2]);
  });

  it("combina los filtros", () => {
    expect(ids({ status: "Finished", search: "net" })).toEqual([2]);
  });
});
