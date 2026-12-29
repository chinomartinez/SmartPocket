import { describe, expect, it } from "vitest";
import type { AccountGetDTO } from "@/api/services/accounts/accountTypes";
import {
  parseReportAccountsChoice,
  resolveReportAccounts,
  toggleReportAccount,
} from "./reportAccounts";

function createAccount(id: number, currencyCode: string, isPrincipal = false): AccountGetDTO {
  return {
    id,
    name: `Cuenta ${id}`,
    icon: { code: "wallet", colorHex: "#FFFFFF" },
    currency: { code: currencyCode, name: currencyCode, symbol: "$" },
    balance: 0,
    includeInBalanceGlobal: true,
    createdAt: "2026-01-01T00:00:00",
    isPrincipal,
  };
}

describe("resolveReportAccounts", () => {
  it("elige todas las cuentas en la moneda de la principal", () => {
    const accounts = [
      createAccount(1, "ARS"),
      createAccount(2, "USD"),
      createAccount(3, "USD", true),
    ];

    expect(resolveReportAccounts(accounts, null)).toEqual({
      currencyCode: "USD",
      accountIds: [2, 3],
      isAll: true,
    });
  });

  it("si ninguna es principal usa la moneda de la primera", () => {
    const accounts = [createAccount(1, "ARS"), createAccount(2, "USD"), createAccount(3, "ARS")];

    expect(resolveReportAccounts(accounts, null)).toEqual({
      currencyCode: "ARS",
      accountIds: [1, 3],
      isAll: true,
    });
  });

  it("sin cuentas no hay nada para elegir", () => {
    expect(resolveReportAccounts([], { currencyCode: "ARS", accountIds: [1] })).toBeNull();
  });

  describe("con una selección guardada", () => {
    const accounts = [
      createAccount(1, "ARS", true),
      createAccount(2, "ARS"),
      createAccount(3, "USD"),
      createAccount(4, "USD"),
    ];

    it("usa la moneda y las cuentas guardadas", () => {
      expect(resolveReportAccounts(accounts, { currencyCode: "USD", accountIds: [4] })).toEqual({
        currencyCode: "USD",
        accountIds: [4],
        isAll: false,
      });
    });

    it("si se guardó todas, una cuenta nueva de esa moneda entra sola", () => {
      const withNewAccount = [...accounts, createAccount(5, "USD")];

      expect(
        resolveReportAccounts(withNewAccount, { currencyCode: "USD", accountIds: "all" }),
      ).toEqual({ currencyCode: "USD", accountIds: [3, 4, 5], isAll: true });
    });

    it("ignora una cuenta guardada que ya no existe", () => {
      expect(resolveReportAccounts(accounts, { currencyCode: "USD", accountIds: [4, 99] })).toEqual({
        currencyCode: "USD",
        accountIds: [4],
        isAll: false,
      });
    });

    it("si las guardadas son las únicas que quedan, no cuentan como todas", () => {
      expect(
        resolveReportAccounts(accounts, { currencyCode: "USD", accountIds: [3, 4, 99] }),
      ).toEqual({ currencyCode: "USD", accountIds: [3, 4], isAll: false });
    });

    it("ignora una cuenta guardada que es de otra moneda", () => {
      expect(resolveReportAccounts(accounts, { currencyCode: "USD", accountIds: [1, 4] })).toEqual({
        currencyCode: "USD",
        accountIds: [4],
        isAll: false,
      });
    });

    it("si no queda ninguna de las guardadas, vuelve a la selección inicial", () => {
      expect(resolveReportAccounts(accounts, { currencyCode: "USD", accountIds: [98, 99] })).toEqual(
        { currencyCode: "ARS", accountIds: [1, 2], isAll: true },
      );
    });

    it.each(["all" as const, [98]])(
      "si no quedan cuentas en la moneda guardada (%s), vuelve a la selección inicial",
      (accountIds) => {
        expect(resolveReportAccounts(accounts, { currencyCode: "EUR", accountIds })).toEqual({
          currencyCode: "ARS",
          accountIds: [1, 2],
          isAll: true,
        });
      },
    );
  });
});

describe("toggleReportAccount", () => {
  const currencyAccounts = [
    createAccount(1, "ARS", true),
    createAccount(2, "ARS"),
    createAccount(3, "ARS"),
  ];

  const select = (...accountIds: number[]) => ({ currencyCode: "ARS", accountIds, isAll: false });

  it("con todas elegidas, tocar una deja solo esa", () => {
    const all = { currencyCode: "ARS", accountIds: [1, 2, 3], isAll: true };

    expect(toggleReportAccount(currencyAccounts, all, 2)).toEqual([2]);
  });

  it("con las tres elegidas de a una, tocar una la quita", () => {
    expect(toggleReportAccount(currencyAccounts, select(1, 2, 3), 2)).toEqual([1, 3]);
  });

  it("suma una cuenta a las elegidas", () => {
    expect(toggleReportAccount(currencyAccounts, select(2), 1)).toEqual([2, 1]);
  });

  it("quita una cuenta de las elegidas", () => {
    expect(toggleReportAccount(currencyAccounts, select(1, 2), 1)).toEqual([2]);
  });

  it("al completar todas, quedan elegidas como todas", () => {
    expect(toggleReportAccount(currencyAccounts, select(1, 2), 3)).toBe("all");
  });

  it("al quitar la única elegida vuelve a todas: nunca queda sin ninguna", () => {
    expect(toggleReportAccount(currencyAccounts, select(2), 2)).toBe("all");
  });
});

describe("parseReportAccountsChoice", () => {
  it.each([
    { currencyCode: "USD", accountIds: [3, 4] },
    { currencyCode: "ARS", accountIds: "all" },
  ])("lee lo guardado: %o", (choice) => {
    expect(parseReportAccountsChoice(JSON.stringify(choice))).toEqual(choice);
  });

  it.each([
    null,
    "",
    "no es json",
    "null",
    "[1,2]",
    '{"accountIds":"all"}',
    '{"currencyCode":"ARS"}',
    '{"currencyCode":"ARS","accountIds":"todas"}',
    '{"currencyCode":"ARS","accountIds":["1"]}',
  ])("lo que falta o no es válido (%s) no cuenta como elección", (stored) => {
    expect(parseReportAccountsChoice(stored)).toBeNull();
  });
});
