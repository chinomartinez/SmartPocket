import { describe, expect, it, vi } from "vitest";
import type { ApiResponse } from "@/api/types";
import { spApiClient } from "@/api/spApiClient";
import { recurringTransactionService } from "./recurringTransactionService";
import type {
  RecurrencePatternRequest,
  RecurrencePreviewResponse,
  RecurringTransactionCreateCommand,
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
  frequency: "Monthly",
  interval: 1,
  daysOfWeek: [],
  daysOfMonth: [16],
  startDate: "2026-08-10",
  endDate: null,
  occurrenceCount: null,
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

  it("create envía la regla con su patrón, sin el tipo, y devuelve el id", async () => {
    // Arrange
    const created: RecurringTransactionCreateResponse = { id: 7 };
    const response: ApiResponse<RecurringTransactionCreateResponse> = {
      data: created,
      status: 200,
      statusText: "OK",
      headers: {},
    };
    vi.mocked(spApiClient.post).mockResolvedValue(response);

    const command: RecurringTransactionCreateCommand = {
      accountId: 1,
      categoryId: 2,
      description: "Alquiler",
      plannedAmount: 150000,
      frequency: "Weekly",
      interval: 2,
      daysOfWeek: [1, 3],
      daysOfMonth: [],
      startDate: "2026-12-16",
      endDate: null,
      occurrenceCount: 6,
    };

    // Act
    const result = await recurringTransactionService.create(command);

    // Assert
    expect(spApiClient.post).toHaveBeenCalledWith("/recurringtransactions", command);
    expect(result).toEqual(created);
  });

  it("preview envía el patrón con \"Comienza el\" y devuelve el primer vencimiento y los siguientes", async () => {
    // Arrange
    const preview: RecurrencePreviewResponse = {
      dueDates: ["2026-12-15", "2027-01-01", "2027-01-15"],
    };
    const response: ApiResponse<RecurrencePreviewResponse> = {
      data: preview,
      status: 200,
      statusText: "OK",
      headers: {},
    };
    vi.mocked(spApiClient.post).mockResolvedValue(response);

    const pattern: RecurrencePatternRequest = {
      frequency: "Monthly",
      interval: 1,
      daysOfWeek: [],
      daysOfMonth: [1, 15],
      startDate: "2026-12-01",
      endDate: null,
      occurrenceCount: null,
    };

    // Act
    const result = await recurringTransactionService.preview(pattern);

    // Assert
    expect(spApiClient.post).toHaveBeenCalledWith("/recurringtransactions/preview", pattern);
    expect(result).toEqual(["2026-12-15", "2027-01-01", "2027-01-15"]);
  });
});
