/**
 * Acciones sobre una ocurrencia (confirmar, editar el pago, omitir y deshacer) con sus diálogos.
 * Las comparten Próximos y el detalle de la regla: quien las usa pasa `actions` a las filas y
 * muestra `dialogs`.
 */

import { useState, type ReactNode } from "react";
import {
  useSkipOccurrence,
  useUndoOccurrence,
} from "@/api/services/recurring-transactions/useRecurringTransactions";
import type { OccurrenceItemDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { ConfirmActionDialog } from "@/components/ConfirmActionDialog";
import type { OccurrencePaymentMode } from "./occurrencePayment";
import { OccurrencePaymentModal } from "./OccurrencePaymentModal";
import type { OccurrenceActionHandlers } from "./OccurrenceRows";
import { getSkipConfirmationText, getUndoConfirmationText } from "./occurrenceStatus";

export function useOccurrenceActions(today: string): {
  actions: OccurrenceActionHandlers;
  dialogs: ReactNode;
} {
  // Ocurrencia que se está confirmando o cuyo pago se está editando; null con el diálogo cerrado
  const [payment, setPayment] = useState<{
    occurrence: OccurrenceItemDTO;
    mode: OccurrencePaymentMode;
  } | null>(null);

  // Ocurrencia que se está por omitir; null con la confirmación cerrada
  const [skipping, setSkipping] = useState<OccurrenceItemDTO | null>(null);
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
  const [undoing, setUndoing] = useState<OccurrenceItemDTO | null>(null);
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

  const actions: OccurrenceActionHandlers = {
    onConfirm: (occurrence) => setPayment({ occurrence, mode: "confirm" }),
    onEdit: (occurrence) => setPayment({ occurrence, mode: "edit" }),
    onSkip: setSkipping,
    onUndo: setUndoing,
  };

  const dialogs = (
    <>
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

  return { actions, dialogs };
}
