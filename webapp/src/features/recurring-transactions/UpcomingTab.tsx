/**
 * Pestaña Próximos: lo que viene de todas las reglas en el período elegido, desde hoy.
 */

import { useState } from "react";
import { useAccounts } from "@/api/services/accounts/useAccounts";
import { useCategories } from "@/api/services/categories/useCategories";
import {
  useSkipOccurrence,
  useUpcomingOccurrences,
} from "@/api/services/recurring-transactions/useRecurringTransactions";
import { ConfirmActionDialog } from "@/components/ConfirmActionDialog";
import type { UpcomingOccurrenceDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { OccurrenceConfirmModal } from "./OccurrenceConfirmModal";
import { getSkipConfirmationText } from "./occurrenceStatus";
import { UpcomingFilters } from "./UpcomingFilters";
import { UpcomingOccurrenceList } from "./UpcomingOccurrenceList";
import { useUpcomingFilters } from "./useUpcomingFilters";

export function UpcomingTab() {
  const { filters, handlers, request, today } = useUpcomingFilters();

  const { data: accounts = [] } = useAccounts();
  const { data: expenseCategories = [] } = useCategories(false);
  const { data: incomeCategories = [] } = useCategories(true);

  const { data: occurrences = [], isLoading, error } = useUpcomingOccurrences(request);

  // Ocurrencia que se está confirmando; null con el diálogo cerrado
  const [confirming, setConfirming] = useState<UpcomingOccurrenceDTO | null>(null);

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
        onConfirm={setConfirming}
        onSkip={setSkipping}
      />
      <OccurrenceConfirmModal occurrence={confirming} onClose={() => setConfirming(null)} />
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
    </>
  );
}
