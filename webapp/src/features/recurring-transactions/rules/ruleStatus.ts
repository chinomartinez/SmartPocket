/**
 * Etiquetas de estado de una regla, con la paleta semántica.
 */

import type {
  RecurringTransactionGetDTO,
  RecurringTransactionStatus,
} from "@/api/services/recurring-transactions/recurringTransactionTypes";

interface RuleStatusBadge {
  label: string;
  className: string;
}

export const RULE_STATUS_BADGES: Record<RecurringTransactionStatus, RuleStatusBadge> = {
  Active: { label: "Activa", className: "border-emerald-500/40 text-emerald-500" },
  Finished: { label: "Finalizada", className: "border-zinc-500/40 text-zinc-500" },
  Cancelled: { label: "Cancelada", className: "border-orange-500/40 text-orange-500" },
};

/**
 * Opciones del filtro de estado de la pestaña Reglas. null: todos los estados.
 */
export const RULE_STATUS_OPTIONS: { value: RecurringTransactionStatus | null; label: string }[] = [
  { value: null, label: "Todos los estados" },
  { value: "Active", label: "Activas" },
  { value: "Finished", label: "Finalizadas" },
  { value: "Cancelled", label: "Canceladas" },
];

/**
 * Solo se cancela una regla Activa (ticket 12): una Finalizada ya no genera fechas y una Cancelada
 * se vuelve a activar editándola.
 */
export function canCancelRule(rule: Pick<RecurringTransactionGetDTO, "status">): boolean {
  return rule.status === "Active";
}

/**
 * Textos de la confirmación previa a cancelar una regla.
 */
export function getCancelRuleConfirmationText(description: string): {
  title: string;
  description: string;
} {
  return {
    title: `¿Cancelar ${description}?`,
    description:
      "No se van a generar vencimientos después de hoy. Lo ya registrado queda como está, y las " +
      "vencidas se pueden seguir resolviendo. Para volver a activarla, editala.",
  };
}

/**
 * Aviso del diálogo de editar una regla Cancelada: guardar la vuelve a activar (H10).
 */
export const REACTIVATE_ON_SAVE_WARNING =
  "Esta regla está cancelada. Al guardar, vuelve a estar activa desde hoy.";
