/**
 * Recurring Transactions Page
 * Sección Recurrentes con las pestañas Próximos y Reglas (H29)
 */

import { useState } from "react";
import { useSearchParams } from "react-router-dom";
import { PlusIcon } from "@heroicons/react/24/outline";
import { Button } from "@/components/ui/button";
import { cn } from "@/utils/utils";
import { RecurringTransactionFormModal } from "./ruleForm/RecurringTransactionFormModal";
import { RulesTab } from "./rules/RulesTab";
import { UpcomingTab } from "./upcoming/UpcomingTab";

type RecurringTab = "proximos" | "reglas";

const TABS: { value: RecurringTab; label: string }[] = [
  { value: "proximos", label: "Próximos" },
  { value: "reglas", label: "Reglas" },
];

const TAB_PARAM = "tab";

export function RecurringTransactionsPage() {
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [searchParams, setSearchParams] = useSearchParams();

  const activeTab: RecurringTab = searchParams.get(TAB_PARAM) === "reglas" ? "reglas" : "proximos";

  const selectTab = (tab: RecurringTab) => {
    setSearchParams(
      (prev) => {
        const next = new URLSearchParams(prev);
        if (tab === "proximos") next.delete(TAB_PARAM);
        else next.set(TAB_PARAM, tab);
        return next;
      },
      { replace: true },
    );
  };

  return (
    <>
      <div className="mx-auto max-w-5xl">
        <div className="mb-6 flex items-center justify-between gap-4 sm:mb-8">
          <div>
            <h1 className="text-2xl font-bold text-foreground md:text-3xl">
              Recurrentes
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

        <div
          role="tablist"
          aria-label="Recurrentes"
          className="mb-6 flex w-full gap-2 rounded-xl bg-muted/50 p-1 sm:w-fit"
        >
          {TABS.map((tab) => (
            <button
              key={tab.value}
              type="button"
              role="tab"
              id={`recurring-tab-${tab.value}`}
              aria-selected={activeTab === tab.value}
              aria-controls={`recurring-panel-${tab.value}`}
              onClick={() => selectTab(tab.value)}
              className={cn(
                "flex-1 rounded-lg px-4 py-1.5 text-sm font-semibold transition-all duration-200 sm:flex-none",
                activeTab === tab.value
                  ? "bg-sp-blue-500/20 text-foreground"
                  : "text-text-tertiary hover:bg-hover-muted",
              )}
            >
              {tab.label}
            </button>
          ))}
        </div>

        <div
          role="tabpanel"
          id={`recurring-panel-${activeTab}`}
          aria-labelledby={`recurring-tab-${activeTab}`}
        >
          {activeTab === "proximos" ? <UpcomingTab /> : <RulesTab />}
        </div>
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

