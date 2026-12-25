/**
 * Diálogo de eliminar una regla desde la pestaña Reglas: carga el detalle de la regla, que trae la
 * cantidad de pagos registrados, y abre el aviso de eliminar.
 */

import { useRecurringTransaction } from "@/api/services/recurring-transactions/useRecurringTransactions";
import { DeleteRuleDialog } from "./DeleteRuleDialog";

interface RuleDeleteModalProps {
  ruleId: number;
  onClose: () => void;
}

export function RuleDeleteModal({ ruleId, onClose }: RuleDeleteModalProps) {
  // Si falla, el interceptor de errores ya lo avisa
  const { data: rule } = useRecurringTransaction(ruleId);

  if (!rule) return null;

  return <DeleteRuleDialog rule={rule} onClose={onClose} />;
}
