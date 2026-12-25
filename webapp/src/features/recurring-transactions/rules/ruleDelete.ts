/**
 * Textos del aviso de eliminar una regla (H27). Sin pagos es una confirmación simple; con pagos se
 * elige qué pasa con ellos o, si la regla está Activa, cancelarla en lugar de eliminarla.
 */

import type { RecurringTransactionDetailDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { canCancelRule } from "./ruleStatus";

/** Conservar los pagos como transacciones manuales, eliminarlos también o cancelar la regla */
export type RuleDeleteChoice = "keep" | "delete" | "cancel";

export interface RuleDeleteOption {
  value: RuleDeleteChoice;
  label: string;
  description?: string;
}

export interface RuleDeleteText {
  title: string;
  description: string;
  /** Vacío si la regla no tiene pagos */
  options: RuleDeleteOption[];
}

type DeletableRule = Pick<
  RecurringTransactionDetailDTO,
  "description" | "isIncome" | "status" | "registeredPaymentCount"
>;

export function getDeleteRuleText(rule: DeletableRule): RuleDeleteText {
  const title = `¿Eliminar ${rule.description}?`;
  const count = rule.registeredPaymentCount;

  if (count === 0) {
    return {
      title,
      description: "Se eliminan la regla y sus vencimientos pendientes. No se puede deshacer.",
      options: [],
    };
  }

  const paymentWord = rule.isIncome ? "cobro" : "pago";
  const paymentsWord = `${paymentWord}s`;
  const registered = count === 1 ? `1 ${paymentWord} registrado` : `${count} ${paymentsWord} registrados`;
  const canCancel = canCancelRule(rule);

  const options: RuleDeleteOption[] = [
    {
      value: "keep",
      label: `Conservar los ${paymentsWord}`,
      description: "Quedan como transacciones normales y se editan desde Transacciones.",
    },
    {
      value: "delete",
      label: `Eliminar también los ${paymentsWord}`,
      description: "Los saldos de las cuentas cambian.",
    },
  ];

  if (canCancel) {
    options.push({ value: "cancel", label: "Cancelar la regla en lugar de eliminarla" });
  }

  return {
    title,
    description: canCancel
      ? `Esta regla tiene ${registered}. Si solo querés que no vengan más, cancelala.`
      : `Esta regla tiene ${registered}.`,
    options,
  };
}

export function getDeleteRuleConfirmLabel(choice: RuleDeleteChoice): string {
  return choice === "cancel" ? "Cancelar regla" : "Eliminar";
}
