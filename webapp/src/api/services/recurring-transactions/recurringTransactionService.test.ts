import { describe, expect, it, vi } from "vitest";
import type { ApiResponse } from "@/api/types";
import { spApiClient } from "@/api/spApiClient";
import { recurringTransactionService } from "./recurringTransactionService";
import type {
  OccurrencePaymentCommand,
  RecurrencePreviewRequest,
  RecurrencePreviewResponse,
  RecurringTransactionCreateCommand,
  RecurringTransactionCreateResponse,
  RecurringTransactionDetailDTO,
  RecurringTransactionGetDTO,
  RecurringTransactionHistoryRequest,
  RecurringTransactionUpdateCommand,
  OccurrenceItemDTO,
  UpcomingOccurrencesRequest,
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
  status: "Active",
  cancelledOn: null,
  nextOccurrenceDate: "2026-12-16",
  overdueCount: 0,
  currency: { code: "ARS", name: "Peso argentino", symbol: "$" },
  account: { id: 1, name: "Caja", icon: { code: "wallet", colorHex: "#FFFFFF" } },
  category: { id: 2, name: "Alquiler", icon: { code: "home", colorHex: "#FFFFFF" } },
};

const occurrence: OccurrenceItemDTO = {
  recurringTransactionId: 1,
  dueDate: "2026-12-16",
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
};

describe("recurringTransactionService", () => {
  it("getAll devuelve las reglas con su estado y su próxima ocurrencia", async () => {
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
      autoConfirm: true,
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

    const pattern: RecurrencePreviewRequest = {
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
    expect(result).toEqual(preview);
  });

  it("preview al editar envía la regla y devuelve dónde termina", async () => {
    // Arrange
    const preview: RecurrencePreviewResponse = {
      dueDates: ["2027-01-15", "2027-02-15", "2027-03-15"],
      lastDueDate: "2027-08-15",
      remainingCount: 8,
    };
    const response: ApiResponse<RecurrencePreviewResponse> = {
      data: preview,
      status: 200,
      statusText: "OK",
      headers: {},
    };
    vi.mocked(spApiClient.post).mockResolvedValue(response);

    const request: RecurrencePreviewRequest = {
      recurringTransactionId: 1,
      frequency: "Monthly",
      interval: 1,
      daysOfWeek: [],
      daysOfMonth: [15],
      startDate: "2026-09-09",
      endDate: null,
      occurrenceCount: 12,
    };

    // Act
    const result = await recurringTransactionService.preview(request);

    // Assert
    expect(spApiClient.post).toHaveBeenCalledWith("/recurringtransactions/preview", request);
    expect(result).toEqual(preview);
  });

  it("update envía la regla editada a su id, sin el tipo", async () => {
    // Arrange
    const response: ApiResponse<void> = {
      data: undefined,
      status: 204,
      statusText: "No Content",
      headers: {},
    };
    vi.mocked(spApiClient.put).mockResolvedValue(response);

    const command: RecurringTransactionUpdateCommand = {
      accountId: 1,
      categoryId: 2,
      description: "Alquiler",
      plannedAmount: 160000,
      autoConfirm: false,
      frequency: "Monthly",
      interval: 1,
      daysOfWeek: [],
      daysOfMonth: [15],
      startDate: "2026-09-09",
      endDate: null,
      occurrenceCount: 12,
    };

    // Act
    await recurringTransactionService.update(1, command);

    // Assert
    expect(spApiClient.put).toHaveBeenCalledWith("/recurringtransactions/1", command);
  });

  it("getUpcoming pide Próximos hasta la fecha elegida con los filtros y devuelve las ocurrencias", async () => {
    // Arrange
    const response: ApiResponse<OccurrenceItemDTO[]> = {
      data: [occurrence],
      status: 200,
      statusText: "OK",
      headers: {},
    };
    vi.mocked(spApiClient.get).mockResolvedValue(response);

    const request: UpcomingOccurrencesRequest = {
      to: "2026-12-19",
      isIncome: false,
      accountId: 1,
      categoryId: null,
      search: "",
    };

    // Act
    const result = await recurringTransactionService.getUpcoming(request);

    // Assert: los filtros vacíos no se envían
    expect(spApiClient.get).toHaveBeenCalledWith("/recurringtransactions/upcoming", {
      params: { to: "2026-12-19", isIncome: false, accountId: 1 },
    });
    expect(result).toEqual([occurrence]);
  });

  it("confirmOccurrence envía el pago real a la ocurrencia identificada por regla + vencimiento", async () => {
    // Arrange
    const response: ApiResponse<void> = {
      data: undefined,
      status: 200,
      statusText: "OK",
      headers: {},
    };
    vi.mocked(spApiClient.post).mockResolvedValue(response);

    const command: OccurrencePaymentCommand = {
      amount: 152000,
      paymentDate: "2026-12-15",
      accountId: 1,
      categoryId: 2,
      description: "Alquiler diciembre",
    };

    // Act
    await recurringTransactionService.confirmOccurrence(1, "2026-12-16", command);

    // Assert
    expect(spApiClient.post).toHaveBeenCalledWith(
      "/recurringtransactions/1/occurrences/2026-12-16/confirm",
      command,
    );
  });
  it("updateOccurrenceTransaction envía el pago corregido a la transacción de la ocurrencia identificada por regla + vencimiento", async () => {
    // Arrange
    const response: ApiResponse<void> = {
      data: undefined,
      status: 200,
      statusText: "OK",
      headers: {},
    };
    vi.mocked(spApiClient.put).mockResolvedValue(response);

    const command: OccurrencePaymentCommand = {
      amount: 9500,
      paymentDate: "2026-12-14",
      accountId: 3,
      categoryId: 4,
      description: "Netflix diciembre",
    };

    // Act
    await recurringTransactionService.updateOccurrenceTransaction(1, "2026-12-16", command);

    // Assert
    expect(spApiClient.put).toHaveBeenCalledWith(
      "/recurringtransactions/1/occurrences/2026-12-16/transaction",
      command,
    );
  });

  it("getOccurrence pide la ocurrencia identificada por regla + vencimiento", async () => {
    // Arrange
    const response: ApiResponse<{ dueDate: string }> = {
      data: { dueDate: "2026-12-16" },
      status: 200,
      statusText: "OK",
      headers: {},
    };
    vi.mocked(spApiClient.get).mockResolvedValue(response);

    // Act
    const result = await recurringTransactionService.getOccurrence(1, "2026-12-16");

    // Assert
    expect(spApiClient.get).toHaveBeenCalledWith(
      "/recurringtransactions/1/occurrences/2026-12-16",
    );
    expect(result).toEqual({ dueDate: "2026-12-16" });
  });

  it("skipOccurrence omite la ocurrencia identificada por regla + vencimiento, sin body", async () => {
    // Arrange
    const response: ApiResponse<void> = {
      data: undefined,
      status: 200,
      statusText: "OK",
      headers: {},
    };
    vi.mocked(spApiClient.post).mockResolvedValue(response);

    // Act
    await recurringTransactionService.skipOccurrence(1, "2026-12-16");

    // Assert
    expect(spApiClient.post).toHaveBeenCalledWith(
      "/recurringtransactions/1/occurrences/2026-12-16/skip",
    );
  });

  it("undoOccurrence deshace la ocurrencia identificada por regla + vencimiento, sin body", async () => {
    // Arrange
    const response: ApiResponse<void> = {
      data: undefined,
      status: 200,
      statusText: "OK",
      headers: {},
    };
    vi.mocked(spApiClient.post).mockResolvedValue(response);

    // Act
    await recurringTransactionService.undoOccurrence(1, "2026-12-16");

    // Assert
    expect(spApiClient.post).toHaveBeenCalledWith(
      "/recurringtransactions/1/occurrences/2026-12-16/undo",
    );
  });

  it("getById pide el detalle de la regla y devuelve sus Vencidas, sus próximas fechas y sus pagos", async () => {
    // Arrange
    const overdue: OccurrenceItemDTO = { ...occurrence, dueDate: "2026-11-16", status: "Pending" };
    const detail: RecurringTransactionDetailDTO = {
      ...recurringTransaction,
      autoConfirm: true,
      overdue: [overdue],
      nextOccurrences: [{ ...overdue, dueDate: "2026-12-16", status: "Scheduled" }],
      registeredPaymentCount: 3,
    };
    const response: ApiResponse<RecurringTransactionDetailDTO> = {
      data: detail,
      status: 200,
      statusText: "OK",
      headers: {},
    };
    vi.mocked(spApiClient.get).mockResolvedValue(response);

    // Act
    const result = await recurringTransactionService.getById(1);

    // Assert
    expect(spApiClient.get).toHaveBeenCalledWith("/recurringtransactions/1");
    expect(result).toEqual(detail);
  });

  it("getHistory pide el historial de la regla con el período elegido", async () => {
    // Arrange
    const skipped: OccurrenceItemDTO = { ...occurrence, dueDate: "2026-11-16", status: "Skipped" };
    const response: ApiResponse<OccurrenceItemDTO[]> = {
      data: [skipped],
      status: 200,
      statusText: "OK",
      headers: {},
    };
    vi.mocked(spApiClient.get).mockResolvedValue(response);

    const period: RecurringTransactionHistoryRequest = { from: "2026-11-01", to: "2026-11-30" };

    // Act
    const result = await recurringTransactionService.getHistory(1, period);

    // Assert
    expect(spApiClient.get).toHaveBeenCalledWith("/recurringtransactions/1/history", {
      params: { from: "2026-11-01", to: "2026-11-30" },
    });
    expect(result).toEqual([skipped]);
  });

  it("skipOverdue omite todas las vencidas de la regla, sin body", async () => {
    // Arrange
    const response: ApiResponse<void> = {
      data: undefined,
      status: 200,
      statusText: "OK",
      headers: {},
    };
    vi.mocked(spApiClient.post).mockResolvedValue(response);

    // Act
    await recurringTransactionService.skipOverdue(1);

    // Assert
    expect(spApiClient.post).toHaveBeenCalledWith(
      "/recurringtransactions/1/occurrences/skip-overdue",
    );
  });

  it.each([false, true])(
    "remove elimina la regla con deleteTransactions=%s",
    async (deleteTransactions) => {
      // Arrange
      const response: ApiResponse<void> = {
        data: undefined,
        status: 200,
        statusText: "OK",
        headers: {},
      };
      vi.mocked(spApiClient.delete).mockResolvedValue(response);

      // Act
      await recurringTransactionService.remove(7, deleteTransactions);

      // Assert
      expect(spApiClient.delete).toHaveBeenCalledWith("/recurringtransactions/7", {
        params: { deleteTransactions },
      });
    },
  );

  it("cancel cancela la regla, sin body", async () => {
    // Arrange
    const response: ApiResponse<void> = {
      data: undefined,
      status: 200,
      statusText: "OK",
      headers: {},
    };
    vi.mocked(spApiClient.post).mockResolvedValue(response);

    // Act
    await recurringTransactionService.cancel(7);

    // Assert
    expect(spApiClient.post).toHaveBeenCalledWith("/recurringtransactions/7/cancel");
  });
});
