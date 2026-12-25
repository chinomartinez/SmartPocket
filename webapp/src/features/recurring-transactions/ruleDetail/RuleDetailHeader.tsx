/**
 * Encabezado del detalle de la regla: sus datos, su patrón, "Comienza el", el fin, el estado y el
 * sello "Autoconfirmación" (H30), con las acciones Editar, Eliminar y, si está Activa, Cancelar.
 */

import { NoSymbolIcon, PencilIcon, TrashIcon } from "@heroicons/react/24/outline";
import { IconBox } from "@/components/iconBoxes/IconBox";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { formatDateOnlyLabel } from "@/utils/dateHelpers";
import { formatSignedCurrency } from "@/utils/formatters";
import { cn } from "@/utils/utils";
import type { RecurringTransactionDetailDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { describeEnd, describeFrequency } from "../ruleForm/recurrencePattern";
import { canCancelRule, RULE_STATUS_BADGES } from "../rules/ruleStatus";

interface RuleDetailHeaderProps {
  rule: RecurringTransactionDetailDTO;
  onEdit: () => void;
  onCancel: () => void;
  onDelete: () => void;
}

export function RuleDetailHeader({ rule, onEdit, onCancel, onDelete }: RuleDetailHeaderProps) {
  const status = RULE_STATUS_BADGES[rule.status];
  const end = describeEnd(rule);

  return (
    <section className="glass-card rounded-2xl p-4 md:p-6">
      <div className="flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between">
        <div className="flex min-w-0 items-start gap-3">
          <IconBox icon={rule.category.icon} size="md" shape="rounded" backgroundOpacity={20} />
          <div className="min-w-0">
            <div className="flex flex-wrap items-center gap-2">
              <h1 className="truncate text-xl font-bold text-foreground md:text-2xl">
                {rule.description}
              </h1>
              <Badge variant="outline" className={status.className}>
                {status.label}
              </Badge>
              {rule.autoConfirm && (
                <Badge variant="outline" className="border-transparent bg-emerald-500/10 text-emerald-500">
                  Autoconfirmación
                </Badge>
              )}
            </div>
            <p className="mt-1 text-sm text-text-quaternary">
              {rule.account.name} · {rule.category.name}
            </p>
          </div>
        </div>

        <div className="flex shrink-0 items-center gap-3">
          <p
            className={cn(
              "text-xl font-semibold",
              rule.isIncome ? "text-emerald-500" : "text-red-400",
            )}
          >
            {formatSignedCurrency(rule.plannedAmount, rule.isIncome, rule.currency.code)}
          </p>
          <Button type="button" variant="outline" size="sm" onClick={onEdit}>
            <PencilIcon className="h-4 w-4" />
            Editar
          </Button>
          {canCancelRule(rule) && (
            <Button type="button" variant="outline" size="sm" onClick={onCancel}>
              <NoSymbolIcon className="h-4 w-4" />
              Cancelar
            </Button>
          )}
          <Button
            type="button"
            variant="outline"
            size="sm"
            onClick={onDelete}
            className="text-red-400 hover:text-red-500"
          >
            <TrashIcon className="h-4 w-4" />
            Eliminar
          </Button>
        </div>
      </div>

      <dl className="mt-4 grid grid-cols-1 gap-3 text-sm sm:grid-cols-3">
        <div>
          <dt className="text-xs text-text-quaternary">Patrón</dt>
          <dd className="text-foreground">{describeFrequency(rule)}</dd>
        </div>
        <div>
          <dt className="text-xs text-text-quaternary">
            {rule.frequency === "Once" ? "Fecha" : "Comienza el"}
          </dt>
          <dd className="text-foreground">{formatDateOnlyLabel(rule.startDate)}</dd>
        </div>
        {end && (
          <div>
            <dt className="text-xs text-text-quaternary">Termina</dt>
            <dd className="text-foreground">{end}</dd>
          </div>
        )}
        {rule.cancelledOn && (
          <div>
            <dt className="text-xs text-text-quaternary">Cancelada el</dt>
            <dd className="text-foreground">{formatDateOnlyLabel(rule.cancelledOn)}</dd>
          </div>
        )}
      </dl>
    </section>
  );
}
