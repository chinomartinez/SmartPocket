/**
 * Etiquetas de estado de una ocurrencia, con la paleta semántica.
 */

import type {
  OccurrenceStatus,
  OccurrenceItemDTO,
} from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { compareDateOnly, formatDayMonthLabel } from "@/utils/dateHelpers";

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

const AUTO_CONFIRMED_SEAL: OccurrenceBadge = {
  label: "Confirmada automáticamente",
  className: "border-transparent bg-emerald-500/10 text-emerald-500",
};

const AUTO_CONFIRM_FAILED_SEAL: OccurrenceBadge = {
  label: "No se pudo confirmar automáticamente",
  className: "border-transparent bg-amber-500/10 text-amber-500",
};

/**
 * Sello de la confirmación automática, además de la etiqueta de estado. La marca "No se pudo
 * confirmar automáticamente" solo se ve en una Pendiente o Vencida: confirmarla u omitirla la quita.
 */
export function getAutoConfirmSeal(
  occurrence: Pick<OccurrenceItemDTO, "status" | "confirmedBy" | "autoConfirmFailed">,
): OccurrenceBadge | null {
  if (occurrence.status === "Confirmed" && occurrence.confirmedBy === "Automatic") return AUTO_CONFIRMED_SEAL;
  if (occurrence.status === "Pending" && occurrence.autoConfirmFailed) return AUTO_CONFIRM_FAILED_SEAL;
  return null;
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
  const dayAndMonth = formatDayMonthLabel(occurrence.dueDate);

  return {
    title: `¿Omitir el vencimiento del ${dayAndMonth}?`,
    description:
      occurrence.status === "Confirmed"
        ? `Se eliminará el ${occurrence.isIncome ? "cobro" : "pago"} registrado y el saldo de la cuenta vuelve a como estaba.`
        : "No se creará ninguna transacción.",
  };
}

/**
 * Cuántas fechas nombra, como mucho, la confirmación de "Omitir todas las vencidas".
 */
const MAX_LISTED_OVERDUE = 5;

function joinWithAnd(items: string[]): string {
  if (items.length <= 1) return items.join("");
  return `${items.slice(0, -1).join(", ")} y ${items[items.length - 1]}`;
}

/**
 * Textos de la confirmación previa a "Omitir todas las vencidas". Nombra las fechas, salvo que sean
 * más de 5. Ninguna Vencida tiene pago, así que no se borra ninguna transacción.
 */
export function getSkipOverdueConfirmationText(dueDates: string[]): {
  title: string;
  description: string;
} {
  const noTransaction = "No se creará ninguna transacción.";

  if (dueDates.length === 1) {
    return {
      title: "¿Omitir la vencida?",
      description: `El vencimiento del ${formatDayMonthLabel(dueDates[0])} queda omitido. ${noTransaction}`,
    };
  }

  const which =
    dueDates.length > MAX_LISTED_OVERDUE
      ? `Los ${dueDates.length} vencimientos`
      : `Los vencimientos del ${joinWithAnd(dueDates.map(formatDayMonthLabel))}`;

  return {
    title: `¿Omitir las ${dueDates.length} vencidas?`,
    description: `${which} quedan omitidos. ${noTransaction}`,
  };
}

/**
 * Se deshace una Confirmada (pierde su pago) o una Omitida.
 */
export function canUndo(status: OccurrenceStatus): boolean {
  return status === "Confirmed" || status === "Skipped";
}

/**
 * Textos de la confirmación previa a deshacer: si se borra el pago o cobro, y en qué queda.
 * Si el vencimiento ya llegó vuelve a Pendiente; si no, a Programada, o desaparece si la regla ya
 * no genera esa fecha (C10).
 */
export function getUndoConfirmationText(
  occurrence: {
    status: OccurrenceStatus;
    dueDate: string;
    isIncome: boolean;
    disappearsOnUndo: boolean;
  },
  today: string,
): { title: string; description: string } {
  const dayAndMonth = formatDayMonthLabel(occurrence.dueDate);

  const deletedPayment =
    occurrence.status === "Confirmed"
      ? `Se eliminará el ${occurrence.isIncome ? "cobro" : "pago"} registrado y el saldo de la cuenta vuelve a como estaba.`
      : null;

  return {
    title: `¿Deshacer el vencimiento del ${dayAndMonth}?`,
    description: [deletedPayment, getUndoResultText(occurrence, today)].filter(Boolean).join(" "),
  };
}

function getUndoResultText(
  occurrence: { dueDate: string; disappearsOnUndo: boolean },
  today: string,
): string {
  if (compareDateOnly(occurrence.dueDate, today) <= 0) return "Vuelve a quedar pendiente.";
  if (occurrence.disappearsOnUndo) return "Esta fecha ya no está en la regla; al deshacer, desaparece.";
  return "Vuelve a quedar programada.";
}

/**
 * Se edita la transacción de una Confirmada.
 */
export function canEditTransaction(status: OccurrenceStatus): boolean {
  return status === "Confirmed";
}
