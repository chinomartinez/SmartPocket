import { describe, expect, it, vi } from "vitest";
import type { ApiResponse } from "@/api/types";
import { spApiClient } from "@/api/spApiClient";
import { dashboardService } from "./dashboardService";
import type { TransactionRowDTO } from "@/api/services/transactions/transactionTypes";
import type { UpcomingRuleDTO } from "./dashboardTypes";

vi.mock("@/api/spApiClient", () => ({
  spApiClient: {
    get: vi.fn(),
  },
}));

const upcomingRule: UpcomingRuleDTO = {
  recurringTransactionId: 1,
  description: "Alquiler",
  isIncome: false,
  plannedAmount: 150000,
  currency: { code: "ARS", name: "Peso argentino", symbol: "$" },
  account: { id: 1, name: "Caja", icon: { code: "wallet", colorHex: "#FFFFFF" } },
  category: { id: 2, name: "Alquiler", icon: { code: "home", colorHex: "#FFFFFF" } },
  overdueCount: 1,
  nextOccurrence: {
    recurringTransactionId: 1,
    dueDate: "2027-01-16",
    status: "Scheduled",
    confirmedBy: null,
    autoConfirmFailed: false,
    paymentDate: null,
    description: "Alquiler",
    isIncome: false,
    amount: 150000,
    currency: { code: "ARS", name: "Peso argentino", symbol: "$" },
    account: { id: 1, name: "Caja", icon: { code: "wallet", colorHex: "#FFFFFF" } },
    category: { id: 2, name: "Alquiler", icon: { code: "home", colorHex: "#FFFFFF" } },
    disappearsOnUndo: false,
  },
};

describe("dashboardService", () => {
  it("getUpcomingRules pide las reglas de la cuenta y devuelve cada una con lo próximo y sus vencidas", async () => {
    // Arrange
    const response: ApiResponse<UpcomingRuleDTO[]> = {
      data: [upcomingRule],
      status: 200,
      statusText: "OK",
      headers: {},
    };
    vi.mocked(spApiClient.get).mockResolvedValue(response);

    // Act
    const result = await dashboardService.getUpcomingRules(1);

    // Assert
    expect(spApiClient.get).toHaveBeenCalledWith("/dashboard/upcomingoccurrences", {
      params: { accountId: 1 },
    });
    expect(result).toEqual([upcomingRule]);
  });

  it("getRecentTransactions pide la cantidad pedida de recientes de la cuenta al dashboard", async () => {
    // Arrange
    const recent: TransactionRowDTO = {
      id: 3,
      origin: "ManualEntry",
      account: { id: 1, name: "Caja", icon: { code: "wallet", colorHex: "#FFFFFF" } },
      category: { id: 2, name: "Supermercado", isIncome: false, icon: { code: "cart", colorHex: "#FFFFFF" } },
      description: "Compra",
      effectiveDate: "2026-12-20",
      isIncome: false,
      money: { amount: 15000, currencyCode: "ARS" },
    };
    const response: ApiResponse<TransactionRowDTO[]> = {
      data: [recent],
      status: 200,
      statusText: "OK",
      headers: {},
    };
    vi.mocked(spApiClient.get).mockResolvedValue(response);

    // Act
    const result = await dashboardService.getRecentTransactions(4, 1);

    // Assert
    expect(spApiClient.get).toHaveBeenCalledWith("/dashboard/recenttransactions", {
      params: { count: 4, accountId: 1 },
    });
    expect(result).toEqual([recent]);
  });
});
