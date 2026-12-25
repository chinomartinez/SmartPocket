/**
 * Lista de Próximos: arriba todas las Vencidas; debajo lo que viene en el período, por fecha.
 */

import { ErrorAlert } from "@/components/ErrorAlert";
import type { OccurrenceItemDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import type { ApiError } from "@/api/types";
import { splitOverdue } from "../occurrences/occurrenceStatus";
import { OccurrenceRows, type OccurrenceActionHandlers } from "../occurrences/OccurrenceRows";

interface UpcomingOccurrenceListProps {
  occurrences: OccurrenceItemDTO[];
  today: string;
  isLoading: boolean;
  error: ApiError | null;
  actions: OccurrenceActionHandlers;
}

export function UpcomingOccurrenceList({
  occurrences,
  today,
  isLoading,
  error,
  actions,
}: UpcomingOccurrenceListProps) {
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

  const { overdue, upcoming } = splitOverdue(occurrences, today);

  return (
    <div className="space-y-6">
      {overdue.length > 0 && (
        <section aria-labelledby="overdue-title" className="space-y-3">
          <h2 id="overdue-title" className="text-sm font-semibold text-red-500">
            Vencidas ({overdue.length})
          </h2>
          <OccurrenceRows occurrences={overdue} today={today} actions={actions} linkToRule />
        </section>
      )}

      {upcoming.length > 0 ? (
        <OccurrenceRows occurrences={upcoming} today={today} actions={actions} linkToRule />
      ) : (
        <div className="glass-card rounded-2xl p-12 text-center">
          <div className="mb-6 text-6xl">🗓️</div>
          <h3 className="mb-4 text-2xl font-semibold text-foreground">
            No hay vencimientos en este período
          </h3>
          <p className="text-text-quaternary">
            Probá con un período más largo o cambiá los filtros.
          </p>
        </div>
      )}
    </div>
  );
}
