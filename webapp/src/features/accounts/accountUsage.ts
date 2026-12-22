/**
 * Texto de lo que usa una cuenta, para explicar por qué no se puede eliminar.
 */
import type { AccountUsageDTO } from "@/api/services/accounts/accountTypes";
import { formatUsageList } from "@/utils/usageFormatters";

export function formatAccountUsage(usage: AccountUsageDTO): string {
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
  ]);
}
