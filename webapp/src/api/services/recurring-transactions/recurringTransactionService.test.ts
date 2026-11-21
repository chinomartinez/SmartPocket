import { describe, expect, it, vi } from "vitest";
import type { ApiResponse } from "@/api/types";
import { spApiClient } from "@/api/spApiClient";
import { recurringTransactionService } from "./recurringTransactionService";
import type {
  RecurringTransactionCreateResponse,
  RecurringTransactionGetDTO,
} from "./recurringTransactionTypes";

vi.mock("@/api/spApiClient", () => ({
  spApiClient: {
    get: vi.fn(),
    post: vi.fn(),
    put: vi.fn(),
    delete: vi.fn(),
  },
}));

const recurringTransaction: RecurringTransactionGetDTO = {
  id: 1,
  description: "Alquiler",
  isIncome: false,
  plannedAmount: 150000,
  firstDueDate: "2026-08-16",
  nextDueDate: "2026-12-16",
  currency: { code: "ARS", name: "Peso argentino", symbol: "$" },
  account: { id: 1, name: "Caja", icon: { code: "wallet", colorHex: "#FFFFFF" } },
  category: { id: 2, name: "Alquiler", icon: { code: "home", colorHex: "#FFFFFF" } },
};

describe("recurringTransactionService", () => {
  it("getAll devuelve las reglas con su próximo vencimiento", async () => {
    // Arrange
    const response: ApiResponse<RecurringTransactionGetDTO[]> = {
      data: [recurringTransaction],
      status: 200,
      statusText: "OK",
      headers: {},
    };
    vi.mocked(spApiClient.get).mockResolvedValue(response);

    // Act
    const result = await recurringTransactionService.getAll();

    // Assert
    expect(spApiClient.get).toHaveBeenCalledWith("/recurringtransactions");
    expect(result).toEqual([recurringTransaction]);
  });

  it("create envía la regla mensual y devuelve el id", async () => {
    // Arrange
    const created: RecurringTransactionCreateResponse = { id: 7 };
    const response: ApiResponse<RecurringTransactionCreateResponse> = {
      data: created,
      status: 200,
      statusText: "OK",
      headers: {},
    };
    vi.mocked(spApiClient.post).mockResolvedValue(response);

    const command = {
      accountId: 1,
      categoryId: 2,
      isIncome: false,
      description: "Alquiler",
      plannedAmount: 150000,
      firstDueDate: "2026-12-16",
    };

    // Act
    const result = await recurringTransactionService.create(command);

    // Assert
    expect(spApiClient.post).toHaveBeenCalledWith("/recurringtransactions", command);
    expect(result).toEqual(created);
  });
});
