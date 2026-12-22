/**
 * Texto de lo que usa una categoría, para explicar por qué no se puede eliminar ni cambiar de tipo.
 */
import type { CategoryUsageDTO } from "@/api/services/categories/categoryTypes";
import { formatUsageList } from "@/utils/usageFormatters";

export function formatCategoryUsage(usage: CategoryUsageDTO): string {
  return formatUsageList([
    { count: usage.transactionCount, singular: "transacción", plural: "transacciones" },
    {
      count: usage.recurringTransactionCount,
      singular: "regla de Recurrentes",
      plural: "reglas de Recurrentes",
    },
    {
      count: usage.occurrenceCount,
      singular: "ocurrencia guardada de Recurrentes",
      plural: "ocurrencias guardadas de Recurrentes",
    },
    { count: usage.creditCardPurchaseCount, singular: "compra con tarjeta", plural: "compras con tarjeta" },
    {
      count: usage.creditCardSubscriptionCount,
      singular: "suscripción con tarjeta",
      plural: "suscripciones con tarjeta",
    },
  ]);
}

/**
 * Si se puede cambiar el tipo (ingreso o gasto) de una categoría que se edita. Se decide solo con
 * una respuesta nueva: mientras se consulta, o si la consulta falló, el tipo queda fijo.
 */
export function getTypeChangeState(
  usage: CategoryUsageDTO | undefined,
  isChecking: boolean,
): { canChange: boolean; reason?: string } {
  if (isChecking || !usage) return { canChange: false };

  if (usage.isInUse) {
    return {
      canChange: false,
      reason: `Tiene ${formatCategoryUsage(usage)}: una categoría en uso no puede cambiar de tipo.`,
    };
  }

  return { canChange: true };
}
