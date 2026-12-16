/**
 * Etiquetas de estado de una ocurrencia, con la paleta semántica.
 */

import type { OccurrenceStatus } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { compareDateOnly, formatDateOnlyLabel } from "@/utils/dateHelpers";

interface OccurrenceBadge {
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
function isOverdue(status: OccurrenceStatus, dueDate: string, today: string): boolean {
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
 * Separa las Vencidas (van arriba en Próximos) de lo que viene desde hoy. Conserva el orden.
 */
export function splitOverdue<T extends { status: OccurrenceStatus; dueDate: string }>(
  occurrences: T[],
  today: string,
): { overdue: T[]; upcoming: T[] } {
  const overdue: T[] = [];
  const upcoming: T[] = [];

  for (const occurrence of occurrences) {
    (isOverdue(occurrence.status, occurrence.dueDate, today) ? overdue : upcoming).push(occurrence);
  }

  return { overdue, upcoming };
}

/**
 * Se confirma una Programada (por adelantado), una Pendiente, una Vencida o una Omitida (C5).
 */
export function canConfirm(status: OccurrenceStatus): boolean {
  return status === "Scheduled" || status === "Pending" || status === "Skipped";
}

/**
 * Se omite una Programada (por adelantado), una Pendiente, una Vencida o una Confirmada, que
 * pierde su pago (C5).
 */
export function canSkip(status: OccurrenceStatus): boolean {
  return status !== "Skipped";
}

/**
 * Textos de la confirmación previa a omitir. En una Confirmada avisa que se borra el pago o cobro.
 */
export function getSkipConfirmationText(occurrence: {
  status: OccurrenceStatus;
  dueDate: string;
  isIncome: boolean;
}): { title: string; description: string } {
  const dayAndMonth = formatDateOnlyLabel(occurrence.dueDate, { day: "2-digit", month: "2-digit" });

  return {
    title: `¿Omitir el vencimiento del ${dayAndMonth}?`,
    description:
      occurrence.status === "Confirmed"
        ? `Se eliminará el ${occurrence.isIncome ? "cobro" : "pago"} registrado y el saldo de la cuenta vuelve a como estaba.`
        : "No se creará ninguna transacción.",
  };
}

/**
 * Texto del botón del diálogo de confirmar: un gasto se paga y un ingreso se cobra.
 */
export function getConfirmButtonLabel(isIncome: boolean): string {
  return isIncome ? "Registrar cobro" : "Registrar pago";
}
