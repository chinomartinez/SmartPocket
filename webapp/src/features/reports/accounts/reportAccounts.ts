/**
 * Moneda y cuentas que mira Reportes. Siempre son de una sola moneda: nunca se suman distintas.
 */

import { z } from "zod";
import type { AccountGetDTO } from "@/api/services/accounts/accountTypes";

export interface ReportAccounts {
  currencyCode: string;
  accountIds: number[];
  /**
   * Si se eligió "todas". No alcanza con que estén elegidas todas las que hay: elegidas de a una, una
   * cuenta nueva no entra sola.
   */
  isAll: boolean;
}

const reportAccountsChoiceSchema = z.object({
  currencyCode: z.string(),
  accountIds: z.union([z.literal("all"), z.array(z.number())]),
});

/**
 * Lo que eligió el usuario, tal como se guarda. "all" no es la lista de ids: así una cuenta nueva de
 * esa moneda entra sola.
 */
export type ReportAccountsChoice = z.infer<typeof reportAccountsChoiceSchema>;

/**
 * Lee la elección guardada. Si falta o no es válida devuelve null, que es la selección inicial.
 */
export function parseReportAccountsChoice(stored: string | null): ReportAccountsChoice | null {
  if (stored === null) return null;

  try {
    return reportAccountsChoiceSchema.safeParse(JSON.parse(stored)).data ?? null;
  } catch {
    return null;
  }
}

/**
 * Las cuentas elegidas que existen y son de la moneda elegida. Sin elección, o si no queda ninguna,
 * son todas en la moneda de la principal (o de la primera, si ninguna es principal). Devuelve null si
 * no hay cuentas.
 */
export function resolveReportAccounts(
  accounts: AccountGetDTO[],
  choice: ReportAccountsChoice | null,
): ReportAccounts | null {
  if (choice) {
    const isAll = choice.accountIds === "all";
    const accountIds = getCurrencyAccounts(accounts, choice.currencyCode)
      .map((account) => account.id)
      .filter((id) => choice.accountIds === "all" || choice.accountIds.includes(id));

    if (accountIds.length > 0) return { currencyCode: choice.currencyCode, accountIds, isAll };
  }

  const reference = accounts.find((account) => account.isPrincipal) ?? accounts.at(0);
  if (!reference) return null;

  return resolveReportAccounts(accounts, {
    currencyCode: reference.currency.code,
    accountIds: "all",
  });
}

export function getCurrencyAccounts(
  accounts: AccountGetDTO[],
  currencyCode: string,
): AccountGetDTO[] {
  return accounts.filter((account) => account.currency.code === currencyCode);
}

/**
 * Las cuentas que quedan elegidas al tocar una. Con todas elegidas, deja solo esa: es el caso más
 * común y evita quitar las demás de a una. Nunca queda sin ninguna: al quitar la última vuelve a todas.
 */
export function toggleReportAccount(
  currencyAccounts: AccountGetDTO[],
  { accountIds: selectedIds, isAll }: ReportAccounts,
  accountId: number,
): ReportAccountsChoice["accountIds"] {
  if (isAll) return [accountId];

  const next = selectedIds.includes(accountId)
    ? selectedIds.filter((id) => id !== accountId)
    : [...selectedIds, accountId];

  return next.length === 0 || next.length === currencyAccounts.length ? "all" : next;
}
