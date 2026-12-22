/**
 * Texto de lo que usa una categoría, para explicar por qué no se puede eliminar.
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
