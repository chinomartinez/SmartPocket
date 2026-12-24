/**
 * Transaction Validation Schema
 * Schema de validación con Zod para formularios de transacciones
 */

import { z } from "zod";
import { dateOnlySchema } from "@/utils/dateSchema";

/**
 * Schema de validación para crear/editar transacciones
 */
export const manualTransactionSchema = z.object({
  // Tipo de transacción (ingreso o gasto)
  isIncome: z.boolean(),

  // Cuenta asociada
  accountId: z
    .number("Debe seleccionar una cuenta válida")
    .int("Debe ser un número entero")
    .positive("Debe seleccionar una cuenta válida"),

  // Categoría asociada
  categoryId: z
    .number("Debe seleccionar una categoría válida")
    .int("Debe ser un número entero")
    .positive("Debe seleccionar una categoría válida"),

  // Monto de la transacción
  amount: z.number("El monto debe ser un número válido").positive("El monto debe ser mayor a 0"),

  // Fecha efectiva de la transacción
  effectiveDate: dateOnlySchema,

  // Descripción opcional
  description: z
    .string()
    .max(200, "La descripción no puede superar 200 caracteres")
    .optional()
    .or(z.literal("")), // Permitir string vacío

  // Tags opcionales (solo UI - backend no soporta aún)
  // NO se envía al backend en MVP
  tags: z.array(z.string()).optional(),
});

/**
 * Tipo inferido del schema para usar en formularios
 */
export type ManualTransactionFormValues = z.infer<typeof manualTransactionSchema>;
