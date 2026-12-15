/**
 * Pestaña Próximos: lo que viene de todas las reglas en el período elegido, desde hoy.
 */

import { useState } from "react";
import { useAccounts } from "@/api/services/accounts/useAccounts";
import { useCategories } from "@/api/services/categories/useCategories";
import { useUpcomingOccurrences } from "@/api/services/recurring-transactions/useRecurringTransactions";
import type { UpcomingOccurrenceDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { OccurrenceConfirmModal } from "./OccurrenceConfirmModal";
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
      />
      <OccurrenceConfirmModal occurrence={confirming} onClose={() => setConfirming(null)} />
    </>
  );
}
