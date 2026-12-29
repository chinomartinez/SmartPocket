import { beforeEach, describe, expect, it, vi } from "vitest";
import type { AxiosStatic, CreateAxiosDefaults, InternalAxiosRequestConfig } from "axios";
import type { ReportBreakdownRequest, ReportGroup } from "./reportTypes";
import { reportService } from "./reportService";

const { send } = vi.hoisted(() => ({ send: vi.fn<(url: URL) => void>() }));

// Solo se reemplaza el envío: la URL la arma el cliente HTTP real, que es el que decide cómo viajan
// las listas
vi.mock("axios", async (importOriginal) => {
  const original = await importOriginal<{ default: AxiosStatic }>();
  const axios = original.default;
  const adapter = async (config: InternalAxiosRequestConfig) => {
    send(new URL(axios.getUri(config)));
    return { data: [], status: 200, statusText: "OK", headers: {}, config };
  };

  return {
    ...original,
    default: {
      ...axios,
      create: (config?: CreateAxiosDefaults) => axios.create({ ...config, adapter }),
    },
  };
});

const GROUPS: { group: ReportGroup; params: string }[] = [
  { group: { kind: "Category", categoryId: 7 }, params: "group.kind=Category&group.categoryId=7" },
  { group: { kind: "Transfers" }, params: "group.kind=Transfers" },
  { group: { kind: "CreditCard" }, params: "group.kind=CreditCard" },
];

const PERIOD_REQUEST: ReportBreakdownRequest = {
  accountIds: [1, 2],
  grouping: "Month",
  periodStart: "2026-12-01",
  isIncome: false,
};

/** La ruta y los parámetros del único pedido que se envió */
function getSentRequest() {
  expect(send).toHaveBeenCalledOnce();
  const { pathname, search } = send.mock.calls[0][0];

  return `${pathname.replace(/^.*(?=\/reports\/)/, "")}${search}`;
}

describe("reportService", () => {
  beforeEach(() => {
    send.mockClear();
    vi.spyOn(console, "log").mockImplementation(() => {});
  });

  it("getEvolution sin un grupo manda solo las cuentas y la agrupación", async () => {
    await reportService.getEvolution({ accountIds: [1, 2], grouping: "Year" });

    expect(getSentRequest()).toBe("/reports/evolution?accountIds=1&accountIds=2&grouping=Year");
  });

  it.each(GROUPS)("getEvolution con un grupo manda su tipo y $params", async ({ group, params }) => {
    await reportService.getEvolution({
      accountIds: [1, 2],
      grouping: "Month",
      selection: { group, isIncome: true },
    });

    expect(getSentRequest()).toBe(
      `/reports/evolution?accountIds=1&accountIds=2&grouping=Month&isIncome=true&${params}`,
    );
  });

  it("getBreakdown manda las cuentas, el período y el tipo", async () => {
    await reportService.getBreakdown(PERIOD_REQUEST);

    expect(getSentRequest()).toBe(
      "/reports/breakdown?accountIds=1&accountIds=2&grouping=Month&periodStart=2026-12-01&isIncome=false",
    );
  });

  it.each(GROUPS)("getGroupTransactions manda $params", async ({ group, params }) => {
    await reportService.getGroupTransactions({ ...PERIOD_REQUEST, group });

    expect(getSentRequest()).toBe(
      `/reports/transactions?accountIds=1&accountIds=2&grouping=Month&periodStart=2026-12-01&isIncome=false&${params}`,
    );
  });
});
