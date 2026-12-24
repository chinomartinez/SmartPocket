/**
 * Transaction Form Modal
 * Modal para crear y editar transacciones con validación dual (client + server)
 */

import { useState, useEffect } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import {
  useCreateManualTransaction,
  useUpdateManualTransaction,
  useManualTransaction,
  useDeleteManualTransaction,
} from "@/api/services/transactions/useTransactions";
import { useAccounts } from "@/api/services/accounts/useAccounts";
import { useCategories } from "@/api/services/categories/useCategories";
import { manualTransactionSchema, type ManualTransactionFormValues } from "./manualTransactionSchema";
import { useFormErrorHandler } from "@/hooks/useFormErrorHandler";
import type { ApiError } from "@/api/types";
import {
  Dialog,
  DialogContent,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  Form,
  FormControl,
  FormField,
  FormItem,
  FormLabel,
  FormMessage,
} from "@/components/ui/form";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { Button } from "@/components/ui/button";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Calendar, Trash2 } from "lucide-react";
import { IconBox } from "@/components/iconBoxes/IconBox";
import { ErrorAlert } from "@/components/ErrorAlert";
import { DeleteConfirmationDialog } from "@/components/DeleteConfirmationDialog";
import { MiniCalculator } from "./MiniCalculator";
import { cn } from "@/utils/utils";
import { todayDateOnly } from "@/utils/dateHelpers";
import { getNumericInputChangeValue, getNumericInputValue } from "@/utils/numericInput";
import { handleIdSelectChange } from "@/utils/selectInput";

interface ManualTransactionFormModalProps {
  transactionId?: number;
  open: boolean;
  onOpenChange: (open: boolean) => void;
}

function getCreateValues(principalAccountId?: number): ManualTransactionFormValues {
  return {
    isIncome: false,
    accountId: principalAccountId ?? 0,
    categoryId: 0,
    amount: 0,
    effectiveDate: todayDateOnly(),
    description: "",
    tags: [],
  };
}

export function ManualTransactionFormModal({
  transactionId,
  open,
  onOpenChange,
}: ManualTransactionFormModalProps) {
  // Derivar modo del transactionId
  const mode: "create" | "edit" = transactionId ? "edit" : "create";

  // Fetch transaction data solo en modo edición
  const { data: transaction, isLoading: fetchingTransaction } = useManualTransaction(transactionId!, {
    enabled: mode === "edit" && !!transactionId && open,
  });

  const { data: accounts, isLoading: accountsLoading } = useAccounts();
  const createMutation = useCreateManualTransaction();
  const updateMutation = useUpdateManualTransaction();
  const deleteMutation = useDeleteManualTransaction();
  const activeMutation = mode === "create" ? createMutation : updateMutation;

  // Calcular cuenta principal para usar como default
  const principalAccountId = accounts?.find((a) => a.isPrincipal)?.id;

  // Form con sincronización automática via 'values' (reemplaza useEffect de reset)
  const form = useForm<ManualTransactionFormValues>({
    resolver: zodResolver(manualTransactionSchema),
    values:
      mode === "edit" && transaction
        ? {
            isIncome: transaction.isIncome,
            accountId: transaction.accountId,
            categoryId: transaction.categoryId,
            amount: transaction.accountMoney.amount,
            effectiveDate: transaction.effectiveDate,
            description: transaction.description || "",
            tags: [],
          }
        : getCreateValues(principalAccountId),
  });

  // Estado derivado: tipo de transacción determina categorías disponibles
  const isIncome = form.watch("isIncome");
  const { data: categories, isLoading: categoriesLoading } = useCategories(isIncome);

  // Estado de mini calculadora
  const [showCalculator, setShowCalculator] = useState(false);

  // Estado de dialog de confirmación de eliminación
  const [showDeleteDialog, setShowDeleteDialog] = useState(false);

  // Calcular visibilidad del botón de eliminar (solo en modo edit)
  const showDeleteButton = mode === "edit" && !!transaction;

  // Cerrar calculadora al cambiar tipo de transacción
  useEffect(() => {
    if (showCalculator) {
      setShowCalculator(false);
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [isIncome]);

  const handleFormError = useFormErrorHandler(form);

  // La categoría elegida es del tipo anterior: al cambiar de tipo se vuelve a elegir
  const handleTypeChange = (nextIsIncome: boolean) => {
    if (nextIsIncome === isIncome) return;

    form.setValue("isIncome", nextIsIncome);
    form.setValue("categoryId", 0);
  };

  const handleUseCalculatorResult = (value: number) => {
    form.setValue("amount", value);
    setShowCalculator(false);
  };

  const handleOpenChange = (isOpen: boolean) => {
    if (!isOpen) {
      activeMutation.reset();
      deleteMutation.reset();
      form.reset(getCreateValues(principalAccountId));
    }
    onOpenChange(isOpen);
  };

  const handleDelete = () => {
    if (!transactionId) return;

    deleteMutation.mutate(transactionId, {
      onSuccess: () => {
        setShowDeleteDialog(false);
        handleOpenChange(false);
      },
      onError: () => {
        setShowDeleteDialog(false);
      },
    });
  };

  const onSubmit = (data: ManualTransactionFormValues) => {
    const payload = {
      accountId: data.accountId,
      categoryId: data.categoryId,
      amount: data.amount,
      effectiveDate: data.effectiveDate,
      description: data.description || undefined,
      isIncome: data.isIncome,
    };

    if (mode === "create") {
      createMutation.mutate(payload, {
        onSuccess: () => handleOpenChange(false),
        onError: handleFormError,
      });
    } else {
      updateMutation.mutate(
        { id: transactionId!, data: payload },
        {
          onSuccess: () => handleOpenChange(false),
          onError: handleFormError,
        },
      );
    }
  };

  const isLoadingData =
    mode === "edit" && (fetchingTransaction || accountsLoading || categoriesLoading);

  const isSubmitting = activeMutation.isPending;
  const apiError = activeMutation.error as ApiError | null;

  if (isLoadingData) {
    return (
      <Dialog open={open} onOpenChange={handleOpenChange}>
        <DialogContent className="sm:max-w-md modal-form">
          <DialogHeader>
            <DialogTitle>Cargando transacción...</DialogTitle>
          </DialogHeader>
          <div className="flex items-center justify-center py-12">
            <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-sp-blue-600"></div>
          </div>
        </DialogContent>
      </Dialog>
    );
  }

  return (
    <Dialog open={open} onOpenChange={handleOpenChange}>
      <DialogContent className="modal-form flex max-h-[calc(100dvh-2rem)] flex-col overflow-hidden sm:max-w-md">
        <DialogHeader className="pb-4 border-b border-border-subtle">
          <DialogTitle>
            {mode === "create" ? "Nueva transacción" : "Editar transacción"}
          </DialogTitle>
        </DialogHeader>

        <Form {...form}>
          <form
            onSubmit={form.handleSubmit(onSubmit)}
            className="min-h-0 flex-1 space-y-4 overflow-y-auto"
          >
            {apiError && <ErrorAlert error={apiError} />}

            {/* Cuenta */}
            <FormField
              control={form.control}
              name="accountId"
              render={({ field }) => (
                <FormItem>
                  <FormLabel className="text-[11px] font-semibold tracking-wider uppercase text-muted-foreground text-center block">
                    Cuenta
                  </FormLabel>
                  <Select
                    onValueChange={(value) => handleIdSelectChange(value, field.onChange)}
                    value={
                      field.value === 0
                        ? (principalAccountId?.toString() ?? "")
                        : field.value.toString()
                    }
                    disabled={accountsLoading}
                  >
                    <FormControl>
                      <SelectTrigger className="w-full justify-center [&>span]:flex [&>span]:items-center [&>span]:gap-2">
                        <SelectValue placeholder="Selecciona una cuenta" />
                      </SelectTrigger>
                    </FormControl>
                    <SelectContent position="popper" align="center">
                      {accounts?.map((account) => (
                        <SelectItem
                          key={account.id}
                          value={account.id.toString()}
                          className="justify-center"
                        >
                          <div className="flex items-center gap-2">
                            <IconBox
                              icon={account.icon}
                              size="xs"
                              shape="rounded"
                              backgroundOpacity={20}
                            />
                            <span>
                              {account.name} ({account.currency.code})
                            </span>
                          </div>
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                  <FormMessage />
                </FormItem>
              )}
            />

            {/* Tipo de Transacción */}
            <FormField
              control={form.control}
              name="isIncome"
              render={({ field }) => (
                <FormItem>
                  <FormLabel className="text-[11px] font-semibold tracking-wider uppercase text-muted-foreground">
                    Tipo de Transacción
                  </FormLabel>
                  <FormControl>
                    <div className="flex gap-2 p-1 rounded-xl bg-muted/50">
                      <button
                        type="button"
                        onClick={() => handleTypeChange(false)}
                        className={cn(
                          "flex-1 py-2 px-3 sm:px-4 rounded-lg text-sm font-semibold transition-all duration-200 border",
                          field.value === false
                            ? "bg-destructive/15 text-destructive border-destructive/30"
                            : "text-muted-foreground border-transparent hover:bg-muted/30",
                        )}
                      >
                        💸 Gasto
                      </button>
                      <button
                        type="button"
                        onClick={() => handleTypeChange(true)}
                        className={cn(
                          "flex-1 py-2 px-3 sm:px-4 rounded-lg text-sm font-semibold transition-all duration-200 border",
                          field.value === true
                            ? "bg-emerald-500/15 text-emerald-400 border-emerald-500/30"
                            : "text-muted-foreground border-transparent hover:bg-muted/30",
                        )}
                      >
                        💰 Ingreso
                      </button>
                    </div>
                  </FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />

            {/* Mini Calculadora (se muestra condicionalmente) */}
            {showCalculator && (
              <MiniCalculator
                onClose={() => setShowCalculator(false)}
                onUseResult={handleUseCalculatorResult}
              />
            )}

            {/* Campos ocultos cuando calculadora está activa */}
            {!showCalculator && (
              <>
                {/* Monto */}
                <FormField
                  control={form.control}
                  name="amount"
                  render={({ field }) => (
                    <FormItem>
                      <FormLabel className="text-[11px] font-semibold tracking-wider uppercase text-muted-foreground">
                        Monto
                      </FormLabel>
                      <FormControl>
                        <div className="flex gap-2">
                          <div className="flex-1 relative">
                            <Input
                              type="number"
                              step="0.01"
                              min="0"
                               placeholder="0.00"
                               {...field}
                               value={getNumericInputValue(field.value, true)}
                               onChange={(e) => field.onChange(getNumericInputChangeValue(e))}
                            />
                          </div>
                          <Button
                            type="button"
                            variant="ghost"
                            size="icon"
                            onClick={() => setShowCalculator(!showCalculator)}
                            className={cn(
                              "shrink-0 text-lg",
                              showCalculator && "bg-sp-blue-500/20 border border-sp-blue-500/40",
                            )}
                            title="Mini Calculadora"
                            aria-label="Abrir calculadora"
                            aria-expanded={showCalculator}
                          >
                            🔢
                          </Button>
                        </div>
                      </FormControl>
                      <FormMessage />
                    </FormItem>
                  )}
                />

                {/* Categoría */}
                <FormField
                  control={form.control}
                  name="categoryId"
                  render={({ field }) => (
                    <FormItem>
                      <FormLabel className="text-[11px] font-semibold tracking-wider uppercase text-muted-foreground">
                        Categoría
                      </FormLabel>
                      <Select
                        onValueChange={(value) => handleIdSelectChange(value, field.onChange)}
                        value={field.value?.toString()}
                        disabled={categoriesLoading}
                      >
                        <FormControl>
                          <SelectTrigger>
                            <SelectValue placeholder="Selecciona una categoría" />
                          </SelectTrigger>
                        </FormControl>
                        <SelectContent>
                          {categories?.map((category) => (
                            <SelectItem key={category.id} value={category.id.toString()}>
                              <div className="flex items-center gap-2">
                                <IconBox
                                  icon={category.icon}
                                  size="xs"
                                  shape="rounded"
                                  backgroundOpacity={20}
                                />
                                <span>{category.name}</span>
                              </div>
                            </SelectItem>
                          ))}
                        </SelectContent>
                      </Select>
                      <FormMessage />
                    </FormItem>
                  )}
                />

                {/* Fecha */}
                <FormField
                  control={form.control}
                  name="effectiveDate"
                  render={({ field }) => (
                    <FormItem>
                      <FormLabel className="text-[11px] font-semibold tracking-wider uppercase text-muted-foreground">
                        Fecha
                      </FormLabel>
                      <FormControl>
                        <div className="relative">
                          <Input type="date" {...field} className="pr-10" />
                          <Calendar className="absolute right-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground pointer-events-none" />
                        </div>
                      </FormControl>
                      <FormMessage />
                    </FormItem>
                  )}
                />

                {/* Descripción */}
                <FormField
                  control={form.control}
                  name="description"
                  render={({ field }) => (
                    <FormItem>
                      <FormLabel className="text-[11px] font-semibold tracking-wider uppercase text-muted-foreground">
                        Descripción (opcional)
                      </FormLabel>
                      <FormControl>
                        <Textarea
                          placeholder="Ej: Compra en supermercado, pago de servicios..."
                          className="resize-none"
                          rows={3}
                          {...field}
                        />
                      </FormControl>
                      <FormMessage />
                    </FormItem>
                  )}
                />

                {/* Tags (próximamente) */}
                <FormField
                  control={form.control}
                  name="tags"
                  render={() => (
                    <FormItem>
                      <FormLabel className="text-[11px] font-semibold tracking-wider uppercase text-muted-foreground">
                        Etiquetas (próximamente)
                        <span className="ml-2 text-[10px] normal-case tracking-normal font-normal text-text-tertiary">
                          Backend en desarrollo
                        </span>
                      </FormLabel>
                      <FormControl>
                        <Input
                          placeholder="Ej: viaje, trabajo, personal..."
                          disabled
                          className="cursor-not-allowed opacity-50"
                          title="Esta función estará disponible próximamente cuando el backend la soporte"
                        />
                      </FormControl>
                      <p className="text-xs text-text-tertiary">
                        Podrás agregar etiquetas cuando la función esté disponible en el backend
                      </p>
                    </FormItem>
                  )}
                />
              </>
            )}

            {/* Botones de acción */}
            <DialogFooter className="shrink-0 flex-col gap-3 border-t border-border-subtle pt-4 sm:flex-row sm:items-center sm:justify-between">
              {/* Botón Eliminar - Solo en modo edit */}
              {showDeleteButton ? (
                <Button
                  type="button"
                  variant="outline"
                  onClick={() => setShowDeleteDialog(true)}
                  disabled={isSubmitting}
                  className="border-red-500/50 text-red-400 hover:bg-red-500/10 hover:border-red-500"
                >
                  <Trash2 className="h-4 w-4 mr-2" />
                  Eliminar
                </Button>
              ) : (
                <div /> // Placeholder para mantener espacio cuando el botón de eliminar no se muestra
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
                  {isSubmitting
                    ? "Guardando..."
                    : mode === "create"
                      ? "Crear transacción"
                      : "Guardar cambios"}
                </Button>
              </div>
            </DialogFooter>
          </form>
        </Form>

        {/* Dialog de confirmación de eliminación */}
        <DeleteConfirmationDialog
          open={showDeleteDialog}
          onOpenChange={setShowDeleteDialog}
          onConfirm={handleDelete}
          itemName=""
          itemType="transacción"
          description="¿Estás seguro de que deseas eliminar esta transacción? Esta acción no se puede deshacer."
          isDeleting={deleteMutation.isPending}
        />
      </DialogContent>
    </Dialog>
  );
}
