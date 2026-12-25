/**
 * Selector de cuenta con su ícono y su moneda. Va dentro de un FormItem.
 */

import type { AccountGetDTO } from "@/api/services/accounts/accountTypes";
import { IconBox } from "@/components/iconBoxes/IconBox";
import { FormControl } from "@/components/ui/form";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";

interface AccountSelectProps {
  accounts: AccountGetDTO[];
  /** 0: ninguna elegida */
  value: number;
  onChange: (accountId: number) => void;
  disabled?: boolean;
}

export function AccountSelect({ accounts, value, onChange, disabled }: AccountSelectProps) {
  return (
    <Select
      onValueChange={(selected) => onChange(parseInt(selected))}
      value={value === 0 ? "" : value.toString()}
      disabled={disabled}
    >
      <FormControl>
        <SelectTrigger className="w-full">
          <SelectValue placeholder="Selecciona una cuenta" />
        </SelectTrigger>
      </FormControl>
      <SelectContent position="popper" align="center">
        {accounts.map((account) => (
          <SelectItem key={account.id} value={account.id.toString()}>
            <div className="flex items-center gap-2">
              <IconBox icon={account.icon} size="xs" shape="rounded" backgroundOpacity={20} />
              <span>
                {account.name} ({account.currency.code})
              </span>
            </div>
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  );
}
