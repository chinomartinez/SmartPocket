/**
 * Category Schema
 * Esquema de validación con Zod para formularios de categorías
 */
import { z } from "zod";
import { getCategoryIcons } from "@/components/iconBoxes/iconMap";

/**
 * Schema de validación para crear/editar categorías. El ícono tiene que ser de la lista del tipo
 * elegido: al cambiar de tipo, el formulario borra el ícono y el color para que se elijan de nuevo.
 */
export const categorySchema = z
  .object({
    name: z
      .string()
      .min(1, "El nombre es requerido")
      .min(3, "El nombre debe tener al menos 3 caracteres")
      .max(50, "El nombre no puede superar 50 caracteres"),

    icon: z.object({
      code: z.string().min(1, "Elegí un ícono"),
      colorHex: z
        .string()
        .min(1, "Elegí un color")
        .regex(/^#[0-9A-Fa-f]{6}$/, "Debe ser un color hexadecimal válido (ej: #FF5733)"),
    }),

    isIncome: z.boolean(),
  })
  .superRefine((values, ctx) => {
    const { code } = values.icon;
    if (!code) return;

    const isOfType = getCategoryIcons(values.isIncome).some((option) => option.code === code);
    if (!isOfType) {
      ctx.addIssue({
        code: "custom",
        path: ["icon", "code"],
        message: `Elegí un ícono de ${values.isIncome ? "ingreso" : "gasto"}`,
      });
    }
  });

/**
 * Type inferido del schema para usar en formularios
 */
export type CategoryFormValues = z.infer<typeof categorySchema>;
