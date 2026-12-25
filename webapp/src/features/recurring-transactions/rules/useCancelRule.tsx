/**
 * Cancelar una regla con confirmación previa, desde la pestaña Reglas y desde el detalle.
 */

import { useState } from "react";
import { useCancelRecurringTransaction } from "@/api/services/recurring-transactions/useRecurringTransactions";
import type { RecurringTransactionGetDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { ConfirmActionDialog } from "@/components/ConfirmActionDialog";
import { getCancelRuleConfirmationText } from "./ruleStatus";

type CancellableRule = Pick<RecurringTransactionGetDTO, "id" | "description">;

export function useCancelRule() {
  // La regla queda guardada al cerrar, para que el texto no cambie mientras el diálogo se va
  const [rule, setRule] = useState<CancellableRule>();
  const [isOpen, setIsOpen] = useState(false);
  const cancelMutation = useCancelRecurringTransaction();

  const text = getCancelRuleConfirmationText(rule?.description ?? "");

  const requestCancel = (ruleToCancel: CancellableRule) => {
    setRule(ruleToCancel);
    setIsOpen(true);
  };

  const handleConfirm = () => {
    if (!rule) return;

    cancelMutation.mutate(rule.id, { onSuccess: () => setIsOpen(false) });
  };

  const dialog = (
    <ConfirmActionDialog
      open={isOpen}
      onOpenChange={setIsOpen}
      onConfirm={handleConfirm}
      title={text.title}
      description={text.description}
      confirmLabel="Cancelar regla"
      isPending={cancelMutation.isPending}
    />
  );

  return { requestCancel, dialog };
}
