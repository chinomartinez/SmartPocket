/**
 * Pestaña Próximos: lo que viene de todas las reglas en el período elegido, desde hoy.
 */

import { useState } from "react";
import { useAccounts } from "@/api/services/accounts/useAccounts";
import { useCategories } from "@/api/services/categories/useCategories";
import {
  useSkipOccurrence,
  useUndoOccurrence,
  useUpcomingOccurrences,
} from "@/api/services/recurring-transactions/useRecurringTransactions";
import { ConfirmActionDialog } from "@/components/ConfirmActionDialog";
import type { UpcomingOccurrenceDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import type { OccurrencePaymentMode } from "./occurrencePayment";
import { OccurrencePaymentModal } from "./OccurrencePaymentModal";
import { getSkipConfirmationText, getUndoConfirmationText } from "./occurrenceStatus";
import { UpcomingFilters } from "./UpcomingFilters";
import { UpcomingOccurrenceList } from "./UpcomingOccurrenceList";
import { useUpcomingFilters } from "./useUpcomingFilters";

export function UpcomingTab() {
  const { filters, handlers, request, today } = useUpcomingFilters();

  const { data: accounts = [] } = useAccounts();
  const { data: expenseCategories = [] } = useCategories(false);
  const { data: incomeCategories = [] } = useCategories(true);

  const { data: occurrences = [], isLoading, error } = useUpcomingOccurrences(request);

  // Ocurrencia que se está confirmando o cuyo pago se está editando; null con el diálogo cerrado
  const [payment, setPayment] = useState<{
    occurrence: UpcomingOccurrenceDTO;
    mode: OccurrencePaymentMode;
  } | null>(null);

  // Ocurrencia que se está por omitir; null con la confirmación cerrada
  const [skipping, setSkipping] = useState<UpcomingOccurrenceDTO | null>(null);
  const skipMutation = useSkipOccurrence();
  const skipText = skipping ? getSkipConfirmationText(skipping) : null;

  const handleConfirmSkip = () => {
    if (!skipping) return;

    skipMutation.mutate(
      {
        recurringTransactionId: skipping.recurringTransactionId,
        dueDate: skipping.dueDate,
      },
      { onSuccess: () => setSkipping(null) },
    );
  };

  // Ocurrencia que se está por deshacer; null con la confirmación cerrada
  const [undoing, setUndoing] = useState<UpcomingOccurrenceDTO | null>(null);
  const undoMutation = useUndoOccurrence();
  const undoText = undoing ? getUndoConfirmationText(undoing, today) : null;

  const handleConfirmUndo = () => {
    if (!undoing) return;

    undoMutation.mutate(
      {
        recurringTransactionId: undoing.recurringTransactionId,
        dueDate: undoing.dueDate,
      },
      { onSuccess: () => setUndoing(null) },
    );
  };

  return (
    <>
      <UpcomingFilters
        filters={filters}
        handlers={handlers}
        today={today}
        accounts={accounts}
        categories={[...expenseCategories, ...incomeCategories]}
      />
      <UpcomingOccurrenceList
        occurrences={occurrences}
        today={today}
        isLoading={isLoading}
        error={error}
        onConfirm={(occurrence) => setPayment({ occurrence, mode: "confirm" })}
        onEdit={(occurrence) => setPayment({ occurrence, mode: "edit" })}
        onSkip={setSkipping}
        onUndo={setUndoing}
      />
      <OccurrencePaymentModal
        occurrence={payment?.occurrence ?? null}
        mode={payment?.mode ?? "confirm"}
        onClose={() => setPayment(null)}
      />
      <ConfirmActionDialog
        open={skipping !== null}
        onOpenChange={(open) => {
          if (!open) setSkipping(null);
        }}
        onConfirm={handleConfirmSkip}
        title={skipText?.title ?? ""}
        description={skipText?.description ?? ""}
        confirmLabel="Omitir"
        isPending={skipMutation.isPending}
      />
      <ConfirmActionDialog
        open={undoing !== null}
        onOpenChange={(open) => {
          if (!open) setUndoing(null);
        }}
        onConfirm={handleConfirmUndo}
        title={undoText?.title ?? ""}
        description={undoText?.description ?? ""}
        confirmLabel="Deshacer"
        isPending={undoMutation.isPending}
      />
    </>
  );
}
