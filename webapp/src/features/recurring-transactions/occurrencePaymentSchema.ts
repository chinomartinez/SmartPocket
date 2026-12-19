/**
 * Occurrence Payment Schema
 * Schema de validación con Zod para el diálogo del pago de una ocurrencia: confirmarla o editar
 * su transacción
 */

import { z } from "zod";
import { dateOnlySchema } from "@/utils/dateSchema";
import { todayDateOnly } from "@/utils/dateHelpers";

export const occurrencePaymentSchema = z.object({
  amount: z.number("El monto debe ser un número válido").positive("El monto debe ser mayor a 0"),

  // Igual que una transacción normal: no puede ser posterior a hoy
  paymentDate: dateOnlySchema.refine(
    (date) => date <= todayDateOnly(),
    "La fecha de pago no puede ser posterior a hoy",
  ),

  accountId: z
    .number("Seleccioná una cuenta válida")
    .int("Seleccioná una cuenta válida")
    .positive("Seleccioná una cuenta"),

  // Del mismo tipo que la categoría planificada: el selector solo ofrece esas
  categoryId: z
    .number("Seleccioná una categoría válida")
    .int("Seleccioná una categoría válida")
    .positive("Seleccioná una categoría"),

  description: z
    .string()
    .trim()
    .min(1, "La descripción es obligatoria")
    .max(300, "La descripción no puede superar 300 caracteres"),
});

export type OccurrencePaymentFormValues = z.infer<typeof occurrencePaymentSchema>;
