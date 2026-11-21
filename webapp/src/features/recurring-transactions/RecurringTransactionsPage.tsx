/**
 * Recurring Transactions Page
 * Página de próximos pagos e ingresos con sus reglas
 */

import { useState } from "react";
import { PlusIcon } from "@heroicons/react/24/outline";
import { Button } from "@/components/ui/button";
import { RecurringTransactionFormModal } from "./RecurringTransactionFormModal";
import { RecurringTransactionList } from "./RecurringTransactionList";
import { useRecurringTransactions } from "@/api/services/recurring-transactions/useRecurringTransactions";

export function RecurringTransactionsPage() {
  const [isModalOpen, setIsModalOpen] = useState(false);

  const { data: recurringTransactions = [], isLoading, error } = useRecurringTransactions();

  return (
    <>
      <div className="mx-auto max-w-5xl">
        <div className="mb-6 flex items-center justify-between gap-4 sm:mb-8">
          <div>
            <h1 className="text-2xl font-bold text-foreground md:text-3xl">
              Próximos pagos e ingresos
            </h1>
            <p className="mt-1 text-sm text-text-quaternary">
              Planificá tus gastos e ingresos recurrentes
            </p>
          </div>
          <Button
            onClick={() => setIsModalOpen(true)}
            className="flex items-center gap-2"
            aria-label="Nueva transacción recurrente"
          >
            <PlusIcon className="h-5 w-5" />
            <span className="hidden sm:inline">Nuevo</span>
          </Button>
        </div>

        <RecurringTransactionList
          recurringTransactions={recurringTransactions}
          isLoading={isLoading}
          error={error}
        />
      </div>

      {isModalOpen && (
        <RecurringTransactionFormModal
          open={isModalOpen}
          onOpenChange={setIsModalOpen}
        />
      )}
    </>
  );
}
