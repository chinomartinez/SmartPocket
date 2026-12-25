/**
 * Diálogo de editar una regla desde la pestaña Reglas: carga el detalle de la regla (con su
 * confirmación automática) y abre el diálogo de regla en modo editar.
 */

import { useRecurringTransaction } from "@/api/services/recurring-transactions/useRecurringTransactions";
import { RecurringTransactionFormModal } from "./RecurringTransactionFormModal";

interface RuleEditModalProps {
  ruleId: number;
  onClose: () => void;
}

export function RuleEditModal({ ruleId, onClose }: RuleEditModalProps) {
  // Si falla, el interceptor de errores ya lo avisa
  const { data: rule } = useRecurringTransaction(ruleId);

  if (!rule) return null;

  return (
    <RecurringTransactionFormModal
      open
      onOpenChange={(isOpen) => {
        if (!isOpen) onClose();
      }}
      rule={rule}
    />
  );
}
