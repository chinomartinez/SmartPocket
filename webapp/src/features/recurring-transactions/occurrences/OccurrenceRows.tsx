/**
 * Filas de ocurrencias con su estado, su monto, su fecha y las acciones según el estado (C5).
 * Las usan Próximos y el detalle de la regla.
 */

import { Link } from "react-router-dom";
import { IconBox } from "@/components/iconBoxes/IconBox";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { getRecurringDetailPath } from "@/router/routes";
import { formatDateOnlyLabel, formatDaysUntil } from "@/utils/dateHelpers";
import { formatSignedCurrency } from "@/utils/formatters";
import { getOccurrenceBadge } from "@/utils/occurrenceBadges";
import { cn } from "@/utils/utils";
import type { OccurrenceItemDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import {
  canConfirm,
  canEditTransaction,
  canSkip,
  canUndo,
  getAutoConfirmSeal,
} from "./occurrenceStatus";

/**
 * Acciones sobre una ocurrencia. Cada una abre su diálogo o su confirmación.
 */
export interface OccurrenceActionHandlers {
  onConfirm: (occurrence: OccurrenceItemDTO) => void;
  onEdit: (occurrence: OccurrenceItemDTO) => void;
  onSkip: (occurrence: OccurrenceItemDTO) => void;
  onUndo: (occurrence: OccurrenceItemDTO) => void;
}

interface OccurrenceRowsProps {
  occurrences: OccurrenceItemDTO[];
  today: string;
  actions: OccurrenceActionHandlers;
  /** La descripción lleva al detalle de la regla. En el detalle no hace falta */
  linkToRule?: boolean;
}

export function OccurrenceRows({ occurrences, today, actions, linkToRule = false }: OccurrenceRowsProps) {
  return (
    <ul className="space-y-3">
      {occurrences.map((occurrence) => {
        const status = getOccurrenceBadge(occurrence.status, occurrence.dueDate, today);
        const seal = getAutoConfirmSeal(occurrence);

        return (
          <li
            key={`${occurrence.recurringTransactionId}-${occurrence.dueDate}`}
            className="glass-card flex items-center justify-between gap-4 rounded-xl p-4"
          >
            <div className="flex min-w-0 flex-1 items-center gap-3">
              <IconBox
                icon={occurrence.category.icon}
                size="sm"
                shape="rounded"
                backgroundOpacity={20}
              />
              <div className="min-w-0 flex-1">
                <div className="flex flex-wrap items-center gap-2">
                  {linkToRule ? (
                    <Link
                      to={getRecurringDetailPath(occurrence.recurringTransactionId)}
                      className="truncate text-sm font-medium text-foreground hover:underline"
                    >
                      {occurrence.description}
                    </Link>
                  ) : (
                    <p className="truncate text-sm font-medium text-foreground">
                      {occurrence.description}
                    </p>
                  )}
                  <Badge variant="outline" className={status.className}>
                    {status.label}
                  </Badge>
                  {seal && (
                    <Badge variant="outline" className={seal.className}>
                      {seal.label}
                    </Badge>
                  )}
                </div>
                <p className="mt-1 truncate text-xs text-text-quaternary">
                  {occurrence.account.name} · {occurrence.category.name}
                </p>
              </div>
            </div>

            <div className="ml-3 shrink-0 text-right">
              <p
                className={cn(
                  "text-sm font-semibold",
                  occurrence.isIncome ? "text-emerald-500" : "text-red-400",
                )}
              >
                {formatSignedCurrency(
                  occurrence.amount,
                  occurrence.isIncome,
                  occurrence.currency.code,
                )}
              </p>
              <p className="mt-1 whitespace-nowrap text-xs text-muted-foreground">
                {formatDateOnlyLabel(occurrence.dueDate)} · {formatDaysUntil(occurrence.dueDate, today)}
              </p>
              <div className="mt-2 flex justify-end gap-2">
                {canUndo(occurrence.status) && (
                  <Button
                    type="button"
                    variant="ghost"
                    size="sm"
                    onClick={() => actions.onUndo(occurrence)}
                  >
                    Deshacer
                  </Button>
                )}
                {canSkip(occurrence.status) && (
                  <Button
                    type="button"
                    variant="ghost"
                    size="sm"
                    onClick={() => actions.onSkip(occurrence)}
                  >
                    Omitir
                  </Button>
                )}
                {canEditTransaction(occurrence.status) && (
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    onClick={() => actions.onEdit(occurrence)}
                  >
                    Editar
                  </Button>
                )}
                {canConfirm(occurrence.status) && (
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    onClick={() => actions.onConfirm(occurrence)}
                  >
                    Confirmar
                  </Button>
                )}
              </div>
            </div>
          </li>
        );
      })}
    </ul>
  );
}
