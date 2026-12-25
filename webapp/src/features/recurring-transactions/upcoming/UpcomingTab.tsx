/**
 * Pestaña Próximos: lo que viene de todas las reglas en el período elegido, desde hoy.
 */

import { useAccounts } from "@/api/services/accounts/useAccounts";
import { useCategories } from "@/api/services/categories/useCategories";
import { useUpcomingOccurrences } from "@/api/services/recurring-transactions/useRecurringTransactions";
import { UpcomingFilters } from "./UpcomingFilters";
import { UpcomingOccurrenceList } from "./UpcomingOccurrenceList";
import { useOccurrenceActions } from "../occurrences/useOccurrenceActions";
import { useUpcomingFilters } from "./useUpcomingFilters";

export function UpcomingTab() {
  const { filters, handlers, request, today } = useUpcomingFilters();

  const { data: accounts = [] } = useAccounts();
  const { data: expenseCategories = [] } = useCategories(false);
  const { data: incomeCategories = [] } = useCategories(true);

  const { data: occurrences = [], isLoading, error } = useUpcomingOccurrences(request);
  const { actions, dialogs } = useOccurrenceActions(today);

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
        actions={actions}
      />
      {dialogs}
    </>
  );
}
