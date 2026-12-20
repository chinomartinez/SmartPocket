/**
 * Etiquetas de estado de una ocurrencia de una regla recurrente, con la paleta semántica, y el
 * texto de la cantidad de Vencidas. Las comparten Recurrentes y el dashboard.
 */

import type { OccurrenceStatus } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { compareDateOnly } from "@/utils/dateHelpers";

export interface OccurrenceBadge {
  label: string;
  className: string;
}

const OCCURRENCE_STATUS_BADGES: Record<OccurrenceStatus, OccurrenceBadge> = {
  Scheduled: { label: "Programada", className: "border-slate-400/40 text-slate-400" },
  Pending: { label: "Pendiente", className: "border-amber-500/40 text-amber-500" },
  Confirmed: { label: "Confirmada", className: "border-emerald-500/40 text-emerald-500" },
  Skipped: { label: "Omitida", className: "border-zinc-500/40 text-zinc-500" },
};

const OVERDUE_BADGE: OccurrenceBadge = {
  label: "Vencida",
  className: "border-red-500/40 text-red-500",
};

/**
 * Una Pendiente con fecha anterior a hoy es una Vencida: es una etiqueta, no un estado.
 */
export function isOverdue(status: OccurrenceStatus, dueDate: string, today: string): boolean {
  return status === "Pending" && compareDateOnly(dueDate, today) < 0;
}

export function getOccurrenceBadge(
  status: OccurrenceStatus,
  dueDate: string,
  today: string,
): OccurrenceBadge {
  return isOverdue(status, dueDate, today) ? OVERDUE_BADGE : OCCURRENCE_STATUS_BADGES[status];
}

/**
 * Estilo del badge con la cantidad de Vencidas de una regla.
 */
export const OVERDUE_COUNT_BADGE_CLASS_NAME = "border-transparent bg-red-500/10 text-red-500";

/**
 * Cantidad de Vencidas de una regla: "1 vencida" o "3 vencidas".
 */
export function formatOverdueCount(count: number): string {
  return count === 1 ? "1 vencida" : `${count} vencidas`;
}
