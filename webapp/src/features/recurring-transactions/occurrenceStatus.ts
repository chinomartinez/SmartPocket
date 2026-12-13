/**
 * Etiquetas de estado de una ocurrencia, con la paleta semántica.
 */

import type { OccurrenceStatus } from "@/api/services/recurring-transactions/recurringTransactionTypes";

export const OCCURRENCE_STATUS_BADGES: Record<OccurrenceStatus, { label: string; className: string }> = {
  Scheduled: { label: "Programada", className: "border-slate-400/40 text-slate-400" },
  Pending: { label: "Pendiente", className: "border-amber-500/40 text-amber-500" },
  Confirmed: { label: "Confirmada", className: "border-emerald-500/40 text-emerald-500" },
  Skipped: { label: "Omitida", className: "border-zinc-500/40 text-zinc-500" },
};
