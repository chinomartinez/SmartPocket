/**
 * Etiquetas de estado de una regla, con la paleta semántica.
 */

import type { RecurringTransactionStatus } from "@/api/services/recurring-transactions/recurringTransactionTypes";

interface RuleStatusBadge {
  label: string;
  className: string;
}

export const RULE_STATUS_BADGES: Record<RecurringTransactionStatus, RuleStatusBadge> = {
  Active: { label: "Activa", className: "border-emerald-500/40 text-emerald-500" },
  Finished: { label: "Finalizada", className: "border-zinc-500/40 text-zinc-500" },
};

/**
 * Opciones del filtro de estado de la pestaña Reglas. null: todos los estados.
 */
export const RULE_STATUS_OPTIONS: { value: RecurringTransactionStatus | null; label: string }[] = [
  { value: null, label: "Todos los estados" },
  { value: "Active", label: "Activas" },
  { value: "Finished", label: "Finalizadas" },
];
