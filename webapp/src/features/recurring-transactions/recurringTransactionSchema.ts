/**
 * Recurring Transaction Schema
 * Schema de validación con Zod para el formulario de reglas mensuales
 */

import { z } from "zod";
import { dateOnlySchema } from "@/utils/dateSchema";

export const recurringTransactionSchema = z.object({
  isIncome: z.boolean(),

  description: z
    .string()
    .trim()
    .min(1, "La descripción es requerida")
    .max(300, "La descripción no puede superar 300 caracteres"),

  accountId: z
    .number("Debe seleccionar una cuenta válida")
    .int("Debe ser un número entero")
    .positive("Debe seleccionar una cuenta válida"),

  categoryId: z
    .number("Debe seleccionar una categoría válida")
    .int("Debe ser un número entero")
    .positive("Debe seleccionar una categoría válida"),

  plannedAmount: z.number("El monto debe ser un número válido").positive("El monto debe ser mayor a 0"),

  firstDueDate: dateOnlySchema,
});

export type RecurringTransactionFormValues = z.infer<typeof recurringTransactionSchema>;
