/**
 * Category Form Modal
 * Modal para crear y editar categorías con validación dual (client + server)
 */

import { useState, useMemo } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { TrashIcon } from "@heroicons/react/24/outline";
import {
  useCreateCategory,
  useUpdateCategory,
  useDeleteCategory,
  useCategoryUsage,
} from "@/api/services/categories/useCategories";
import { formatCategoryUsage, getTypeChangeState } from "./categoryUsage";
import { useFormErrorHandler } from "@/hooks/useFormErrorHandler";
import { categorySchema, type CategoryFormValues } from "./categorySchema";
import type { CategoryGetDTO } from "@/api/services/categories/categoryTypes";
import type { ApiError } from "@/api/types";
import {
  Dialog,
  DialogContent,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { DeleteConfirmationDialog } from "@/components/DeleteConfirmationDialog";
import {
  Form,
  FormControl,
  FormField,
  FormItem,
  FormLabel,
  FormMessage,
} from "@/components/ui/form";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { ErrorAlert } from "@/components/ErrorAlert";
import { getCategoryIcons } from "@/components/iconBoxes/iconMap";

// ============================================================================
// Types
// ============================================================================

interface CategoryFormModalProps {
  category?: CategoryGetDTO;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  defaultIsIncome?: boolean;
}

// ============================================================================
// Constants
// ============================================================================

// Sin ícono ni color: el usuario los elige siempre (el schema rechaza los vacíos)
const DEFAULT_FORM_VALUES: CategoryFormValues = {
  name: "",
  icon: {
    code: "",
    colorHex: "",
  },
  isIncome: false,
};

// Lo que muestra el selector nativo mientras no hay color elegido; no se guarda
const NO_COLOR_PREVIEW = "#808080";

// ============================================================================
// Component
// ============================================================================

export function CategoryFormModal({
  category,
  open,
  onOpenChange,
  defaultIsIncome,
}: CategoryFormModalProps) {
  // Derivar modo del category
  const mode: "create" | "edit" = category ? "edit" : "create";

  // Hooks
  const createMutation = useCreateCategory();
  const updateMutation = useUpdateCategory();
  const deleteMutation = useDeleteCategory();
  const activeMutation = mode === "create" ? createMutation : updateMutation;

  // Form setup con sincronización automática via 'values'
  const form = useForm<CategoryFormValues>({
    resolver: zodResolver(categorySchema),
    values:
      mode === "edit" && category
        ? {
            name: category.name,
            icon: category.icon,
            isIncome: category.isIncome,
          }
        : {
            ...DEFAULT_FORM_VALUES,
            isIncome: defaultIsIncome ?? false,
          },
  });

  const handleFormError = useFormErrorHandler(form);

  // Estado local para dialog de confirmación de eliminación
  const [showDeleteDialog, setShowDeleteDialog] = useState(false);

  // Una categoría en uso no se puede eliminar: se revisa al abrir el diálogo y se decide solo con
  // la respuesta nueva, no con la de la caché
  const usageQuery = useCategoryUsage(category?.id ?? 0, showDeleteDialog);
  const blockedReason =
    !usageQuery.isFetching && usageQuery.data?.isInUse
    ? `"${category?.name ?? ""}" tiene ${formatCategoryUsage(usageQuery.data)}. Una categoría en uso no se puede eliminar.`
    : undefined;

  // El tipo de una categoría en uso no se cambia: se revisa al abrir la edición, con la respuesta
  // nueva. Al crear, el tipo siempre se elige
  const typeUsageQuery = useCategoryUsage(category?.id ?? 0, open && mode === "edit");
  const typeChange =
    mode === "create"
      ? { canChange: true }
      : getTypeChangeState(typeUsageQuery.data, typeUsageQuery.isFetching);

  // Estado derivado: tipo de categoría determina iconos disponibles
  const selectedType = form.watch("isIncome");
  const availableIcons = useMemo(() => getCategoryIcons(selectedType), [selectedType]);

  // ============================================================================
  // Handlers
  // ============================================================================

  // Los íconos son distintos para ingreso y para gasto: al cambiar de tipo se eligen de nuevo el
  // ícono y el color
  const handleTypeChange = (nextIsIncome: boolean) => {
    if (nextIsIncome === selectedType) return;

    form.setValue("isIncome", nextIsIncome);
    form.setValue("icon.code", "");
    form.setValue("icon.colorHex", "");
  };

  const handleOpenChange = (isOpen: boolean) => {
    if (!isOpen) {
      activeMutation.reset();
      form.reset(DEFAULT_FORM_VALUES);
    }
    onOpenChange(isOpen);
  };

  const onSubmit = (data: CategoryFormValues) => {
    if (mode === "create") {
      createMutation.mutate(data, {
        onSuccess: () => handleOpenChange(false),
        onError: handleFormError,
      });
    } else if (mode === "edit" && category) {
      updateMutation.mutate(
        { id: category.id, data },
        {
          onSuccess: () => handleOpenChange(false),
          onError: handleFormError,
        },
      );
    }
  };

  const handleDelete = () => {
    if (!category) return;

    deleteMutation.mutate(category.id, {
      onSuccess: () => {
        setShowDeleteDialog(false);
        onOpenChange(false);
      },
      onError: () => {
        // Toast automático ya se muestra en main.tsx
        setShowDeleteDialog(false);
      },
    });
  };

  // ============================================================================
  // Render
  // ============================================================================

  const isSubmitting = activeMutation.isPending;
  const apiError = activeMutation.error as ApiError | null;
  const showDeleteButton = mode === "edit" && category && !category.isDefault;

  return (
    <Dialog open={open} onOpenChange={handleOpenChange}>
      <DialogContent className="modal-form flex max-h-[calc(100dvh-2rem)] flex-col overflow-hidden sm:max-w-md">
        <DialogHeader className="pb-4 border-b border-border-subtle">
          <DialogTitle>{mode === "create" ? "Nueva categoría" : "Editar categoría"}</DialogTitle>
        </DialogHeader>

        <Form {...form}>
          <form
            onSubmit={form.handleSubmit(onSubmit)}
            className="flex min-h-0 flex-1 flex-col"
          >
            <div className="min-h-0 flex-1 space-y-4 overflow-y-auto pb-4">
            {/* Error Alert - Solo errores generales (sin propertyName) */}
            {apiError && <ErrorAlert error={apiError} />}

            {/* Campo: Nombre */}
            <FormField
              control={form.control}
              name="name"
              render={({ field }) => (
                <FormItem>
                  <FormLabel>Nombre</FormLabel>
                  <FormControl>
                    <Input placeholder="Ej: Comida, Salario, Transporte..." {...field} />
                  </FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />

            {/* Campo: Tipo (Ingreso/Gasto) - Al editar, solo si la categoría no está en uso */}
            <FormField
              control={form.control}
              name="isIncome"
              render={({ field }) => (
                <FormItem>
                  <FormLabel>Tipo de Categoría</FormLabel>
                  <FormControl>
                    <div className="flex gap-3">
                      <Button
                        type="button"
                        variant={field.value === false ? "destructive" : "outline"}
                        onClick={() => handleTypeChange(false)}
                        disabled={!typeChange.canChange}
                        className="flex-1"
                      >
                        💸 Gasto
                      </Button>
                      <Button
                        type="button"
                        variant={field.value === true ? "success" : "outline"}
                        onClick={() => handleTypeChange(true)}
                        disabled={!typeChange.canChange}
                        className="flex-1"
                      >
                        💰 Ingreso
                      </Button>
                    </div>
                  </FormControl>
                  {typeChange.reason && (
                    <p className="text-xs text-muted-foreground">{typeChange.reason}</p>
                  )}
                  <FormMessage />
                </FormItem>
              )}
            />

            {/* Campo: Icono */}
            <FormField
              control={form.control}
              name="icon.code"
              render={({ field }) => (
                <FormItem>
                  <FormLabel>Ícono</FormLabel>
                  <FormControl>
                    <div className="grid grid-cols-4 md:grid-cols-6 gap-2">
                      {availableIcons.map((option) => (
                        <button
                          key={option.code}
                          type="button"
                          onClick={() => field.onChange(option.code)}
                          className={`h-12 flex items-center justify-center text-2xl rounded-lg
                            transition-all duration-200 border-2
                            ${
                              field.value === option.code
                                ? "border-sp-blue-500 bg-sp-blue-500/20 scale-110"
                                : "border-border hover:border-sp-blue-400/50 hover:bg-hover-muted"
                            }
                          `}
                          title={option.label}
                        >
                          {option.symbol}
                        </button>
                      ))}
                    </div>
                  </FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />

            {/* Campo: Color */}
            <FormField
              control={form.control}
              name="icon.colorHex"
              render={({ field }) => (
                <FormItem>
                  <FormLabel>Color</FormLabel>
                  <FormControl>
                    <div className="flex items-center gap-3">
                      {/* Native color input */}
                      <input
                        type="color"
                        value={field.value || NO_COLOR_PREVIEW}
                        onChange={field.onChange}
                        className="h-10 w-16 rounded-lg border-2 border-border bg-transparent cursor-pointer"
                      />
                      {/* Text input para edición manual */}
                      <Input
                        type="text"
                        value={field.value}
                        onChange={field.onChange}
                        placeholder="Elegí un color"
                        className="flex-1 uppercase"
                      />
                      {/* Preview visual */}
                      <div
                        className="h-10 w-10 rounded-lg border-2 border-border flex-shrink-0"
                        style={{ backgroundColor: field.value }}
                      />
                    </div>
                  </FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />

            </div>

            {/* Botones de acción */}
            <DialogFooter className="shrink-0 flex-col gap-3 border-t border-border-subtle pt-4 sm:flex-row sm:items-center sm:justify-between">
              {/* Botón Eliminar - Solo en modo edit y si NO es default */}
              {showDeleteButton ? (
                <Button
                  type="button"
                  variant="outline"
                  onClick={() => setShowDeleteDialog(true)}
                  disabled={isSubmitting}
                  className="border-red-500/50 text-red-400 hover:bg-red-500/10 hover:border-red-500"
                >
                  <TrashIcon className="h-4 w-4 mr-2" />
                  Eliminar
                </Button>
              ) : (
                <div />
              )}

              {/* Botones principales */}
              <div className="flex w-full flex-col gap-3 sm:w-auto sm:flex-row">
                <Button
                  type="button"
                  variant="outline"
                  onClick={() => handleOpenChange(false)}
                  disabled={isSubmitting}
                  className="w-full sm:w-auto"
                >
                  Cancelar
                </Button>
                <Button type="submit" disabled={isSubmitting} className="w-full sm:w-auto">
                  {isSubmitting ? "Guardando..." : mode === "create" ? "Crear" : "Guardar"}
                </Button>
              </div>
            </DialogFooter>
          </form>
        </Form>
      </DialogContent>

      {/* Dialog de confirmación de eliminación */}
      <DeleteConfirmationDialog
        open={showDeleteDialog}
        onOpenChange={setShowDeleteDialog}
        onConfirm={handleDelete}
        itemName={category?.name || ""}
        itemType="categoría"
        isDeleting={deleteMutation.isPending}
        isChecking={usageQuery.isFetching}
        blockedReason={blockedReason}
      />
    </Dialog>
  );
}
