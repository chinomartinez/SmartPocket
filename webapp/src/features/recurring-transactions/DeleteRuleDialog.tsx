/**
 * Aviso de eliminar una regla (H27). Sin pagos es una confirmación simple. Con pagos se elige
 * conservarlos como transacciones normales, eliminarlos también o, si la regla está Activa,
 * cancelarla en lugar de eliminarla.
 */

import { useState } from "react";
import {
  useCancelRecurringTransaction,
  useDeleteRecurringTransaction,
  useRecurringTransaction,
} from "@/api/services/recurring-transactions/useRecurringTransactions";
import type { RecurringTransactionDetailDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import {
  AlertDialog,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from "@/components/ui/alert-dialog";
import { Button } from "@/components/ui/button";
import { cn } from "@/utils/utils";
import { getDeleteRuleConfirmLabel, getDeleteRuleText, type RuleDeleteChoice } from "./ruleDelete";

interface DeleteRuleDialogProps {
  rule: RecurringTransactionDetailDTO;
  onClose: () => void;
  /** Después de eliminar la regla (no al cancelarla) */
  onDeleted?: () => void;
}

export function DeleteRuleDialog({ rule, onClose, onDeleted }: DeleteRuleDialogProps) {
  const [choice, setChoice] = useState<RuleDeleteChoice>("keep");
  const deleteMutation = useDeleteRecurringTransaction();
  const cancelMutation = useCancelRecurringTransaction();

  const text = getDeleteRuleText(rule);
  const isPending = deleteMutation.isPending || cancelMutation.isPending;

  const handleConfirm = () => {
    if (choice === "cancel") {
      cancelMutation.mutate(rule.id, { onSuccess: onClose });
      return;
    }

    deleteMutation.mutate(
      { id: rule.id, deleteTransactions: choice === "delete" },
      {
        onSuccess: () => {
          onClose();
          onDeleted?.();
        },
      },
    );
  };

  return (
    <AlertDialog
      open
      onOpenChange={(isOpen) => {
        if (!isOpen && !isPending) onClose();
      }}
    >
      <AlertDialogContent className="glass-card border-border-subtle">
        <AlertDialogHeader>
          <AlertDialogTitle>{text.title}</AlertDialogTitle>
          <AlertDialogDescription>{text.description}</AlertDialogDescription>
        </AlertDialogHeader>

        {text.options.length > 0 && (
          <fieldset className="space-y-2" disabled={isPending}>
            <legend className="sr-only">Qué hacer con la regla</legend>
            {text.options.map((option) => (
              <label
                key={option.value}
                className={cn(
                  "flex cursor-pointer items-start gap-3 rounded-lg border p-3 text-sm transition-colors",
                  choice === option.value
                    ? "border-primary bg-primary/5"
                    : "border-border-subtle hover:bg-muted/40",
                )}
              >
                <input
                  type="radio"
                  name="rule-delete-choice"
                  value={option.value}
                  checked={choice === option.value}
                  onChange={() => setChoice(option.value)}
                  className="mt-0.5 accent-primary"
                />
                <span>
                  <span className="block font-medium text-foreground">{option.label}</span>
                  {option.description && (
                    <span className="block text-xs text-text-quaternary">{option.description}</span>
                  )}
                </span>
              </label>
            ))}
          </fieldset>
        )}

        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Volver</AlertDialogCancel>
          <Button
            type="button"
            onClick={handleConfirm}
            disabled={isPending}
            className={cn(
              "text-white",
              choice === "cancel"
                ? "bg-amber-600 hover:bg-amber-700"
                : "bg-red-600 hover:bg-red-700",
            )}
          >
            {isPending ? "Procesando..." : getDeleteRuleConfirmLabel(choice)}
          </Button>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}

interface RuleDeleteModalProps {
  ruleId: number;
  onClose: () => void;
}

/**
 * Desde la pestaña Reglas: carga el detalle de la regla, que trae la cantidad de pagos registrados.
 */
export function RuleDeleteModal({ ruleId, onClose }: RuleDeleteModalProps) {
  // Si falla, el interceptor de errores ya lo avisa
  const { data: rule } = useRecurringTransaction(ruleId);

  if (!rule) return null;

  return <DeleteRuleDialog rule={rule} onClose={onClose} />;
}
