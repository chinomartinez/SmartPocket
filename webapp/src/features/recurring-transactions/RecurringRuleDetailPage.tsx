/**
 * Detalle de una regla en su propia página, "Recurrentes › Netflix" (H30): sus datos, sus Vencidas
 * con "Omitir todas las vencidas", sus próximas fechas y su historial, y las acciones Editar,
 * Cancelar y Eliminar. Con un vencimiento en la URL, abre el diálogo de editar el pago de esa
 * ocurrencia: es a donde llevan las filas de Transacciones y de los recientes.
 */

import { useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { ChevronRightIcon } from "@heroicons/react/24/outline";
import {
  useRecurringTransaction,
  useSkipOverdueOccurrences,
} from "@/api/services/recurring-transactions/useRecurringTransactions";
import { ConfirmActionDialog } from "@/components/ConfirmActionDialog";
import { ErrorAlert } from "@/components/ErrorAlert";
import { Button } from "@/components/ui/button";
import { useToday } from "@/hooks/useToday";
import { ROUTES } from "@/router/routes";
import { getSkipOverdueConfirmationText } from "./occurrences/occurrenceStatus";
import { OccurrencePaymentModal } from "./occurrences/OccurrencePaymentModal";
import { OccurrenceRows } from "./occurrences/OccurrenceRows";
import { DeleteRuleDialog } from "./rules/DeleteRuleDialog";
import { RecurringTransactionFormModal } from "./ruleForm/RecurringTransactionFormModal";
import { RuleDetailHeader } from "./ruleDetail/RuleDetailHeader";
import { RuleHistory } from "./ruleDetail/RuleHistory";
import { useCancelRule } from "./rules/useCancelRule";
import { useLinkedOccurrence } from "./ruleDetail/useLinkedOccurrence";
import { useOccurrenceActions } from "./occurrences/useOccurrenceActions";

export function RecurringRuleDetailPage() {
  const { id: idParam } = useParams<{ id: string }>();
  const id = Number(idParam);

  if (!Number.isInteger(id) || id <= 0) {
    return <RuleNotFound />;
  }

  return <RuleDetail id={id} />;
}

function RuleDetail({ id }: { id: number }) {
  const today = useToday();
  const { data: rule, isLoading, error } = useRecurringTransaction(id);
  const { actions, dialogs } = useOccurrenceActions(today);
  const { linkedOccurrence, clearLink } = useLinkedOccurrence(id);

  const [isSkippingOverdue, setIsSkippingOverdue] = useState(false);
  const [isEditing, setIsEditing] = useState(false);
  const [isDeleting, setIsDeleting] = useState(false);
  const navigate = useNavigate();
  const skipOverdueMutation = useSkipOverdueOccurrences();
  const { requestCancel, dialog: cancelDialog } = useCancelRule();

  if (isLoading) {
    return (
      <div className="mx-auto max-w-5xl space-y-6">
        <div className="h-5 w-48 animate-pulse rounded bg-muted" />
        <div className="glass-card h-40 animate-pulse rounded-2xl" />
        <div className="glass-card h-20 animate-pulse rounded-xl" />
      </div>
    );
  }

  if (error?.statusCode === 404) {
    return <RuleNotFound />;
  }

  if (error || !rule) {
    return (
      <div className="mx-auto max-w-5xl">
        <ErrorAlert error={error} />
      </div>
    );
  }

  const skipOverdueText = getSkipOverdueConfirmationText(rule.overdue.map((x) => x.dueDate));

  const handleConfirmSkipOverdue = () => {
    skipOverdueMutation.mutate(rule.id, { onSuccess: () => setIsSkippingOverdue(false) });
  };

  return (
    <>
      <div className="mx-auto max-w-5xl space-y-6">
        <nav aria-label="Ubicación" className="flex items-center gap-1 text-sm text-text-quaternary">
          <Link to={ROUTES.RECURRING} className="hover:text-foreground hover:underline">
            Recurrentes
          </Link>
          <ChevronRightIcon className="h-4 w-4" aria-hidden="true" />
          <span className="truncate text-foreground" aria-current="page">
            {rule.description}
          </span>
        </nav>

        <RuleDetailHeader
          rule={rule}
          onEdit={() => setIsEditing(true)}
          onCancel={() => requestCancel(rule)}
          onDelete={() => setIsDeleting(true)}
        />

        {rule.overdue.length > 0 && (
          <section aria-labelledby="overdue-title" className="space-y-3">
            <div className="flex items-center justify-between gap-4">
              <h2 id="overdue-title" className="text-sm font-semibold text-red-500">
                Vencidas ({rule.overdue.length})
              </h2>
              <Button
                type="button"
                variant="outline"
                size="sm"
                onClick={() => setIsSkippingOverdue(true)}
              >
                Omitir todas las vencidas
              </Button>
            </div>
            <OccurrenceRows occurrences={rule.overdue} today={today} actions={actions} />
          </section>
        )}

        <section aria-labelledby="next-title" className="space-y-3">
          <h2 id="next-title" className="text-sm font-semibold text-foreground">
            Próximas fechas
          </h2>
          {rule.nextOccurrences.length > 0 ? (
            <OccurrenceRows occurrences={rule.nextOccurrences} today={today} actions={actions} />
          ) : (
            <p className="glass-card rounded-xl p-6 text-center text-sm text-text-quaternary">
              Sin próximas fechas.
            </p>
          )}
        </section>

        <RuleHistory ruleId={rule.id} today={today} actions={actions} />
      </div>

      {dialogs}
      <OccurrencePaymentModal occurrence={linkedOccurrence} mode="edit" onClose={clearLink} />
      {cancelDialog}
      {isDeleting && (
        <DeleteRuleDialog
          rule={rule}
          onClose={() => setIsDeleting(false)}
          // La regla ya no existe: se vuelve a la pestaña Reglas
          onDeleted={() => navigate(`${ROUTES.RECURRING}?tab=reglas`)}
        />
      )}
      {isEditing && (
        <RecurringTransactionFormModal open onOpenChange={setIsEditing} rule={rule} />
      )}
      <ConfirmActionDialog
        open={isSkippingOverdue}
        onOpenChange={setIsSkippingOverdue}
        onConfirm={handleConfirmSkipOverdue}
        title={skipOverdueText.title}
        description={skipOverdueText.description}
        confirmLabel="Omitir todas"
        isPending={skipOverdueMutation.isPending}
      />
    </>
  );
}

function RuleNotFound() {
  return (
    <div className="mx-auto max-w-5xl">
      <div className="glass-card rounded-2xl p-12 text-center">
        <div className="mb-6 text-6xl">🔍</div>
        <h1 className="mb-4 text-2xl font-semibold text-foreground">La regla no existe</h1>
        <p className="mb-6 text-text-quaternary">Puede que se haya eliminado.</p>
        <Button asChild variant="outline">
          <Link to={ROUTES.RECURRING}>Volver a Recurrentes</Link>
        </Button>
      </div>
    </div>
  );
}
