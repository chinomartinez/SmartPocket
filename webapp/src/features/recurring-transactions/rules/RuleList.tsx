/**
 * Lista de la pestaña Reglas: grilla en desktop y tarjetas en mobile, con el estado de cada regla,
 * su próxima ocurrencia, su cantidad de Vencidas y las acciones Editar, Cancelar y Eliminar.
 */

import { Link } from "react-router-dom";
import { NoSymbolIcon, PencilIcon, TrashIcon } from "@heroicons/react/24/outline";
import { IconBox } from "@/components/iconBoxes/IconBox";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { ErrorAlert } from "@/components/ErrorAlert";
import { getRecurringDetailPath } from "@/router/routes";
import { formatDateOnlyLabel } from "@/utils/dateHelpers";
import { formatSignedCurrency } from "@/utils/formatters";
import { formatOverdueCount, OVERDUE_COUNT_BADGE_CLASS_NAME } from "@/utils/occurrenceBadges";
import { cn } from "@/utils/utils";
import type { RecurringTransactionGetDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import type { ApiError } from "@/api/types";
import { describeRecurrence } from "../ruleForm/recurrencePattern";
import { canCancelRule, RULE_STATUS_BADGES } from "./ruleStatus";

interface RuleListProps {
  /** Las reglas que cumplen los filtros */
  rules: RecurringTransactionGetDTO[];
  /** Si hay alguna regla, antes de filtrar: decide qué estado vacío se muestra */
  hasRules: boolean;
  isLoading: boolean;
  error: ApiError | null;
  onClearFilters: () => void;
  onEdit: (rule: RecurringTransactionGetDTO) => void;
  onCancel: (rule: RecurringTransactionGetDTO) => void;
  onDelete: (rule: RecurringTransactionGetDTO) => void;
}

export function RuleList({
  rules,
  hasRules,
  isLoading,
  error,
  onClearFilters,
  onEdit,
  onCancel,
  onDelete,
}: RuleListProps) {
  if (isLoading) {
    return (
      <div className="space-y-3">
        {[1, 2, 3].map((i) => (
          <div key={i} className="glass-card animate-pulse rounded-xl p-4">
            <div className="flex items-center gap-3">
              <div className="h-10 w-10 rounded-lg bg-muted" />
              <div className="flex-1 space-y-2">
                <div className="h-4 w-1/3 rounded bg-muted" />
                <div className="h-3 w-1/4 rounded bg-muted" />
              </div>
              <div className="h-4 w-24 rounded bg-muted" />
            </div>
          </div>
        ))}
      </div>
    );
  }

  if (error) {
    return <ErrorAlert error={error} />;
  }

  if (!hasRules) {
    return (
      <div className="glass-card rounded-2xl p-12 text-center">
        <div className="mb-6 text-6xl">📅</div>
        <h3 className="mb-4 text-2xl font-semibold text-foreground">
          No tenés pagos ni ingresos programados
        </h3>
        <p className="text-text-quaternary">
          Creá una regla recurrente para planificar tus gastos e ingresos.
        </p>
      </div>
    );
  }

  if (!rules.length) {
    return (
      <div className="glass-card rounded-2xl p-12 text-center">
        <div className="mb-6 text-6xl">🔍</div>
        <h3 className="mb-4 text-2xl font-semibold text-foreground">
          Ninguna regla coincide con los filtros
        </h3>
        <Button type="button" variant="outline" onClick={onClearFilters}>
          Limpiar filtros
        </Button>
      </div>
    );
  }

  return (
    <>
      {/* Desktop: grilla */}
      <div className="glass-card hidden overflow-x-auto rounded-2xl lg:block">
        <table className="w-full border-collapse text-sm">
          <thead>
            <tr className="border-b border-border-subtle text-left text-xs text-text-quaternary">
              <th className="px-4 py-3 font-medium">Descripción</th>
              <th className="px-4 py-3 font-medium">Cuenta</th>
              <th className="px-4 py-3 font-medium">Categoría</th>
              <th className="px-4 py-3 text-right font-medium">Monto</th>
              <th className="px-4 py-3 font-medium">Patrón</th>
              <th className="px-4 py-3 font-medium">Próxima</th>
              <th className="px-4 py-3 font-medium">Vencidas</th>
              <th className="px-4 py-3 font-medium">Estado</th>
              <th className="px-4 py-3">
                <span className="sr-only">Acciones</span>
              </th>
            </tr>
          </thead>
          <tbody>
            {rules.map((rule) => (
              <tr key={rule.id} className="border-b border-border-subtle/60 last:border-b-0">
                <td className="px-4 py-3">
                  <div className="flex items-center gap-3">
                    <IconBox icon={rule.category.icon} size="sm" shape="rounded" backgroundOpacity={20} />
                    <RuleLink rule={rule} />
                  </div>
                </td>
                <td className="px-4 py-3 text-text-tertiary">{rule.account.name}</td>
                <td className="px-4 py-3 text-text-tertiary">{rule.category.name}</td>
                <td className="whitespace-nowrap px-4 py-3 text-right">
                  <RuleAmount rule={rule} />
                </td>
                <td className="px-4 py-3 text-xs text-muted-foreground">{describeRecurrence(rule)}</td>
                <td className="whitespace-nowrap px-4 py-3 text-xs">
                  <NextOccurrence rule={rule} />
                </td>
                <td className="px-4 py-3">
                  <OverdueCountBadge rule={rule} />
                </td>
                <td className="px-4 py-3">
                  <RuleStatusBadge rule={rule} />
                </td>
                <td className="px-4 py-3 text-right">
                  <RuleActions rule={rule} onEdit={onEdit} onCancel={onCancel} onDelete={onDelete} />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {/* Mobile: tarjetas */}
      <ul className="space-y-3 lg:hidden">
        {rules.map((rule) => (
          <li key={rule.id} className="glass-card flex items-start justify-between gap-4 rounded-xl p-4">
            <div className="flex min-w-0 flex-1 items-start gap-3">
              <IconBox icon={rule.category.icon} size="sm" shape="rounded" backgroundOpacity={20} />
              <div className="min-w-0 flex-1">
                <div className="flex flex-wrap items-center gap-2">
                  <RuleLink rule={rule} className="truncate text-sm" />
                  <RuleStatusBadge rule={rule} />
                  <OverdueCountBadge rule={rule} />
                </div>
                <p className="mt-1 truncate text-xs text-text-quaternary">
                  {rule.account.name} · {rule.category.name}
                </p>
                <p className="mt-0.5 text-xs text-muted-foreground">{describeRecurrence(rule)}</p>
              </div>
            </div>

            <div className="shrink-0 text-right text-xs">
              <RuleAmount rule={rule} />
              <div className="mt-1">
                <NextOccurrence rule={rule} />
              </div>
              <div className="mt-2">
                <RuleActions rule={rule} onEdit={onEdit} onCancel={onCancel} onDelete={onDelete} />
              </div>
            </div>
          </li>
        ))}
      </ul>
    </>
  );
}

/**
 * La descripción de la regla lleva a su detalle.
 */
function RuleLink({ rule, className }: { rule: RecurringTransactionGetDTO; className?: string }) {
  return (
    <Link
      to={getRecurringDetailPath(rule.id)}
      className={cn("font-medium text-foreground hover:underline", className)}
    >
      {rule.description}
    </Link>
  );
}

/**
 * Editar, Eliminar y, si la regla está Activa, Cancelar. Una Cancelada o Finalizada se vuelve a
 * activar editándola.
 */
function RuleActions({
  rule,
  onEdit,
  onCancel,
  onDelete,
}: {
  rule: RecurringTransactionGetDTO;
  onEdit: (rule: RecurringTransactionGetDTO) => void;
  onCancel: (rule: RecurringTransactionGetDTO) => void;
  onDelete: (rule: RecurringTransactionGetDTO) => void;
}) {
  return (
    <div className="flex justify-end gap-2">
      <Button
        type="button"
        variant="outline"
        size="sm"
        onClick={() => onEdit(rule)}
        aria-label={`Editar ${rule.description}`}
        title="Editar"
        className="h-8 w-8 p-0"
      >
        <PencilIcon className="h-4 w-4" />
      </Button>
      {canCancelRule(rule) && (
        <Button
          type="button"
          variant="outline"
          size="sm"
          onClick={() => onCancel(rule)}
          aria-label={`Cancelar ${rule.description}`}
          title="Cancelar"
          className="h-8 w-8 p-0"
        >
          <NoSymbolIcon className="h-4 w-4" />
        </Button>
      )}
      <Button
        type="button"
        variant="outline"
        size="sm"
        onClick={() => onDelete(rule)}
        aria-label={`Eliminar ${rule.description}`}
        title="Eliminar"
        className="h-8 w-8 p-0 text-red-400 hover:text-red-500"
      >
        <TrashIcon className="h-4 w-4" />
      </Button>
    </div>
  );
}

function RuleAmount({ rule }: { rule: RecurringTransactionGetDTO }) {
  return (
    <p
      className={cn(
        "text-sm font-semibold",
        rule.isIncome ? "text-emerald-500" : "text-red-400",
      )}
    >
      {formatSignedCurrency(rule.plannedAmount, rule.isIncome, rule.currency.code)}
    </p>
  );
}

function RuleStatusBadge({ rule }: { rule: RecurringTransactionGetDTO }) {
  const badge = RULE_STATUS_BADGES[rule.status];

  return (
    <Badge variant="outline" className={badge.className}>
      {badge.label}
    </Badge>
  );
}

/**
 * Próxima ocurrencia: lo de hoy sin resolver o lo próximo Programado; nunca una Vencida.
 */
function NextOccurrence({ rule }: { rule: RecurringTransactionGetDTO }) {
  return (
    <p className="whitespace-nowrap text-muted-foreground">
      {rule.nextOccurrenceDate ? formatDateOnlyLabel(rule.nextOccurrenceDate) : "Sin próximas fechas"}
    </p>
  );
}

/**
 * Cantidad de Vencidas, aparte de la próxima ocurrencia. Sin Vencidas no muestra nada.
 */
function OverdueCountBadge({ rule }: { rule: RecurringTransactionGetDTO }) {
  if (rule.overdueCount === 0) {
    return null;
  }

  return (
    <Badge variant="outline" className={cn("whitespace-nowrap", OVERDUE_COUNT_BADGE_CLASS_NAME)}>
      {formatOverdueCount(rule.overdueCount)}
    </Badge>
  );
}
