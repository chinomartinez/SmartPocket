/**
 * Moneda y cuentas que mira Reportes. Cada control se muestra solo si hay algo para elegir: la
 * moneda, si las cuentas son de más de una; las cuentas, si la moneda tiene más de una.
 */

import type { AccountGetDTO } from "@/api/services/accounts/accountTypes";
import type { CurrencyItemDTO } from "@/api/services/currencies/currencyItemDTO";
import { IconBox } from "@/components/iconBoxes/IconBox";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { cn } from "@/utils/utils";
import {
  getCurrencyAccounts,
  toggleReportAccount,
  type ReportAccounts,
  type ReportAccountsChoice,
} from "./reportAccounts";

interface ReportAccountsSelectorProps {
  accounts: AccountGetDTO[];
  selection: ReportAccounts;
  onChange: (choice: ReportAccountsChoice) => void;
}

export function ReportAccountsSelector({
  accounts,
  selection,
  onChange,
}: ReportAccountsSelectorProps) {
  const { currencyCode, accountIds, isAll } = selection;
  const currencies = getCurrencies(accounts);
  const currencyAccounts = getCurrencyAccounts(accounts, currencyCode);

  if (currencies.length === 1 && currencyAccounts.length === 1) return null;

  return (
    <div className="flex flex-col gap-3 md:flex-row md:items-start">
      {currencies.length > 1 && (
        <Select
          value={currencyCode}
          onValueChange={(code) => onChange({ currencyCode: code, accountIds: "all" })}
        >
          <SelectTrigger aria-label="Moneda" className="w-full md:w-56">
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            {currencies.map((currency) => (
              <SelectItem key={currency.code} value={currency.code}>
                {currency.name} ({currency.code})
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      )}

      {currencyAccounts.length > 1 && (
        <div role="group" aria-label="Cuentas" className="flex min-w-0 flex-wrap gap-2">
          <AccountChip
            isSelected={isAll}
            onClick={() => onChange({ currencyCode, accountIds: "all" })}
          >
            Todas
          </AccountChip>
          {currencyAccounts.map((account) => (
            <AccountChip
              key={account.id}
              // Con todas elegidas se marca solo "Todas": tocar una cuenta deja solo esa
              isSelected={!isAll && accountIds.includes(account.id)}
              onClick={() =>
                onChange({
                  currencyCode,
                  accountIds: toggleReportAccount(currencyAccounts, selection, account.id),
                })
              }
            >
              <IconBox icon={account.icon} size="xs" showBackground={false} />
              <span className="truncate">{account.name}</span>
            </AccountChip>
          ))}
        </div>
      )}
    </div>
  );
}

interface AccountChipProps {
  isSelected: boolean;
  onClick: () => void;
  children: React.ReactNode;
}

function AccountChip({ isSelected, onClick, children }: AccountChipProps) {
  return (
    <button
      type="button"
      aria-pressed={isSelected}
      onClick={onClick}
      className={cn(
        "flex h-9 max-w-full items-center gap-1.5 rounded-full border px-4 text-sm font-medium transition-colors duration-200",
        "focus-visible:ring-2 focus-visible:ring-sp-blue-400 focus-visible:outline-none",
        isSelected
          ? "border-sp-blue-400 bg-sp-blue-500/20 text-foreground"
          : "border-border text-text-tertiary hover:bg-hover-muted",
      )}
    >
      {children}
    </button>
  );
}

/** Las monedas de las cuentas, sin repetir y en el orden en que aparecen */
function getCurrencies(accounts: AccountGetDTO[]): CurrencyItemDTO[] {
  return [...new Map(accounts.map(({ currency }) => [currency.code, currency])).values()];
}
