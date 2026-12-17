/**
 * Lista de Próximos: arriba todas las Vencidas; debajo lo que viene en el período, por fecha.
 */

import { IconBox } from "@/components/iconBoxes/IconBox";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { ErrorAlert } from "@/components/ErrorAlert";
import { formatDateOnlyLabel } from "@/utils/dateHelpers";
import { formatSignedCurrency } from "@/utils/formatters";
import { cn } from "@/utils/utils";
import type { UpcomingOccurrenceDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import type { ApiError } from "@/api/types";
import {
  canConfirm,
  canEditTransaction,
  canSkip,
  canUndo,
  getAutoConfirmSeal,
  getOccurrenceBadge,
  splitOverdue,
} from "./occurrenceStatus";
import { formatDaysUntil } from "./upcomingPeriod";

interface UpcomingOccurrenceListProps {
  occurrences: UpcomingOccurrenceDTO[];
  today: string;
  isLoading: boolean;
  error: ApiError | null;
  onConfirm: (occurrence: UpcomingOccurrenceDTO) => void;
  onEdit: (occurrence: UpcomingOccurrenceDTO) => void;
  onSkip: (occurrence: UpcomingOccurrenceDTO) => void;
  onUndo: (occurrence: UpcomingOccurrenceDTO) => void;
}

export function UpcomingOccurrenceList({
  occurrences,
  today,
  isLoading,
  error,
  onConfirm,
  onEdit,
  onSkip,
  onUndo,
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
          <OccurrenceRows occurrences={overdue} today={today} onConfirm={onConfirm} onEdit={onEdit} onSkip={onSkip} onUndo={onUndo} />
        </section>
      )}

      {upcoming.length > 0 ? (
        <OccurrenceRows occurrences={upcoming} today={today} onConfirm={onConfirm} onEdit={onEdit} onSkip={onSkip} onUndo={onUndo} />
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

function OccurrenceRows({
  occurrences,
  today,
  onConfirm,
  onEdit,
  onSkip,
  onUndo,
}: {
  occurrences: UpcomingOccurrenceDTO[];
  today: string;
  onConfirm: (occurrence: UpcomingOccurrenceDTO) => void;
  onEdit: (occurrence: UpcomingOccurrenceDTO) => void;
  onSkip: (occurrence: UpcomingOccurrenceDTO) => void;
  onUndo: (occurrence: UpcomingOccurrenceDTO) => void;
}) {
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
                  <p className="truncate text-sm font-medium text-foreground">
                    {occurrence.description}
                  </p>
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
                    onClick={() => onUndo(occurrence)}
                  >
                    Deshacer
                  </Button>
                )}
                {canSkip(occurrence.status) && (
                  <Button
                    type="button"
                    variant="ghost"
                    size="sm"
                    onClick={() => onSkip(occurrence)}
                  >
                    Omitir
                  </Button>
                )}
                {canEditTransaction(occurrence.status) && (
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    onClick={() => onEdit(occurrence)}
                  >
                    Editar
                  </Button>
                )}
                {canConfirm(occurrence.status) && (
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    onClick={() => onConfirm(occurrence)}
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
