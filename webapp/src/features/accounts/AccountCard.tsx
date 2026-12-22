/**
 * AccountCard Component
 * Card individual para mostrar una cuenta
 */

import { useState } from "react";
import { PencilIcon, TrashIcon } from "@heroicons/react/24/outline";
import { Card } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { DeleteConfirmationDialog } from "@/components/DeleteConfirmationDialog";
import { formatCurrency } from "@/utils/formatters";
import { IconBox } from "@/components/iconBoxes/IconBox";
import type { AccountGetDTO } from "@/api/services/accounts/accountTypes";
import { useAccountUsage } from "@/api/services/accounts/useAccounts";
import { formatAccountUsage } from "./accountUsage";

interface AccountCardProps {
  account: AccountGetDTO;
  onEdit?: (account: AccountGetDTO) => void;
  onDelete?: (accountId: number) => void;
  isDeleting?: boolean;
}

export function AccountCard({ account, onEdit, onDelete, isDeleting }: AccountCardProps) {
  const [showDeleteDialog, setShowDeleteDialog] = useState(false);
  const { name, icon, currency, balance } = account;

  // Una cuenta en uso no se puede eliminar: se revisa al abrir el diálogo y se decide solo con
  // la respuesta nueva, no con la de la caché
  const usageQuery = useAccountUsage(account.id, showDeleteDialog);
  const blockedReason =
    !usageQuery.isFetching && usageQuery.data?.isInUse
    ? `"${name}" tiene ${formatAccountUsage(usageQuery.data)}. Una cuenta en uso no se puede eliminar.`
    : undefined;

  // Formatear balance con símbolo de moneda
  const formattedBalance = formatCurrency(balance, currency.code);

  // Determinar color del balance (positivo/negativo)
  const balanceColor = balance >= 0 ? "text-emerald-400" : "text-red-400";

  return (
    <Card className="glass-card glass-card-hover group overflow-hidden">
      <div className="p-6">
        {/* Header: Icono + Nombre */}
        <div className="flex items-start gap-4 mb-6">
          {/* Icono con color */}
          <IconBox icon={icon} size="md" shape="rounded" backgroundOpacity={20} animated />

          {/* Nombre de la cuenta */}
          <div className="flex-1 min-w-0">
            <h3
              onClick={() => onEdit?.(account)}
              className="text-lg font-semibold text-white truncate cursor-pointer hover:text-sp-blue-300 transition-colors duration-200"
            >
              {name}
            </h3>
            <p className="text-sm text-slate-400">{currency.name}</p>
          </div>
        </div>

        {/* Balance */}
        <div className="space-y-1">
          <p className="text-xs text-text-quaternary uppercase tracking-wider">Saldo disponible</p>
          <p
            className={`text-2xl font-bold ${balanceColor} transition-all duration-300 group-hover:scale-105`}
          >
            {formattedBalance}
          </p>
        </div>

        {/* Footer: Moneda code + Botones de acción */}
        <div className="mt-4 pt-4 border-t border-border-subtle flex items-center justify-between">
          <span className="inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium bg-secondary/50 text-muted-foreground">
            {currency.code}
          </span>
          <div className="flex items-center gap-2">
            {onEdit && (
              <Button
                variant="outline"
                size="sm"
                onClick={() => onEdit(account)}
                className="h-9 w-9 p-0 border-sp-blue-500/30 bg-sp-blue-500/10 hover:bg-sp-blue-500/20 hover:border-sp-blue-400/50 text-sp-blue-300 hover:text-sp-blue-200 transition-all duration-200"
              >
                <PencilIcon className="h-5 w-5" />
              </Button>
            )}
            {onDelete && (
              <Button
                variant="outline"
                size="sm"
                onClick={(e) => {
                  e.stopPropagation();
                  setShowDeleteDialog(true);
                }}
                disabled={isDeleting}
                className="h-9 w-9 p-0 border-red-500/30 bg-red-500/10 hover:bg-red-500/20 hover:border-red-400/50 text-red-300 hover:text-red-200 transition-all duration-200"
              >
                <TrashIcon className="h-5 w-5" />
              </Button>
            )}
          </div>
        </div>
      </div>

      {/* Modal de confirmación de eliminación */}
      <DeleteConfirmationDialog
        open={showDeleteDialog}
        onOpenChange={setShowDeleteDialog}
        onConfirm={() => {
          onDelete?.(account.id);
          setShowDeleteDialog(false);
        }}
        itemName={name}
        itemType="cuenta"
        isDeleting={isDeleting}
        isChecking={usageQuery.isFetching}
        blockedReason={blockedReason}
      />
    </Card>
  );
}
