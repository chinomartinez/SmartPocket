/**
 * Recurring Transaction Form Modal
 * Modal para crear una regla mensual con validación dual (client + server)
 */

import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useCreateRecurringTransaction } from "@/api/services/recurring-transactions/useRecurringTransactions";
import { useAccounts } from "@/api/services/accounts/useAccounts";
import { useCategories } from "@/api/services/categories/useCategories";
import {
  recurringTransactionSchema,
  type RecurringTransactionFormValues,
} from "./recurringTransactionSchema";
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
import { Button } from "@/components/ui/button";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Calendar } from "lucide-react";
import { IconBox } from "@/components/iconBoxes/IconBox";
import { ErrorAlert } from "@/components/ErrorAlert";
import { isValidDateOnly, todayDateOnly } from "@/utils/dateHelpers";
import { getNumericInputChangeValue, getNumericInputValue } from "@/utils/numericInput";

interface RecurringTransactionFormModalProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
}

function getCreateValues(principalAccountId?: number): RecurringTransactionFormValues {
  return {
    isIncome: false,
    description: "",
    accountId: principalAccountId ?? 0,
    categoryId: 0,
    plannedAmount: 0,
    firstDueDate: todayDateOnly(),
  };
}

export function RecurringTransactionFormModal({
  open,
  onOpenChange,
}: RecurringTransactionFormModalProps) {
  const createMutation = useCreateRecurringTransaction();

  const { data: accounts = [], isLoading: accountsLoading } = useAccounts();

  const principalAccountId = accounts.find((account) => account.isPrincipal)?.id;

  const form = useForm<RecurringTransactionFormValues>({
    resolver: zodResolver(recurringTransactionSchema),
    values: getCreateValues(principalAccountId),
  });

  const isIncome = form.watch("isIncome");
  const firstDueDate = form.watch("firstDueDate");

  const { data: categories = [], isLoading: categoriesLoading } = useCategories(isIncome);

  const handleFormError = useFormErrorHandler(form);

  const handleOpenChange = (isOpen: boolean) => {
    if (!isOpen) {
      createMutation.reset();
      form.reset(getCreateValues(principalAccountId));
    }
    onOpenChange(isOpen);
  };

  const handleTypeChange = (value: boolean) => {
    form.setValue("isIncome", value);
    form.setValue("categoryId", 0);
  };

  const onSubmit = (data: RecurringTransactionFormValues) => {
    createMutation.mutate(
      {
        accountId: data.accountId,
        categoryId: data.categoryId,
        isIncome: data.isIncome,
        description: data.description,
        plannedAmount: data.plannedAmount,
        firstDueDate: data.firstDueDate,
      },
      {
        onSuccess: () => handleOpenChange(false),
        onError: handleFormError,
      },
    );
  };

  const isSubmitting = createMutation.isPending;
  const apiError = createMutation.error as ApiError | null;
  const dueDay = isValidDateOnly(firstDueDate) ? Number(firstDueDate.slice(8, 10)) : null;

  return (
    <Dialog open={open} onOpenChange={handleOpenChange}>
      <DialogContent className="modal-form flex max-h-[calc(100dvh-2rem)] flex-col overflow-hidden sm:max-w-md">
        <DialogHeader className="border-b border-border-subtle pb-4">
          <DialogTitle>Nueva transacción recurrente</DialogTitle>
        </DialogHeader>

        <Form {...form}>
          <form onSubmit={form.handleSubmit(onSubmit)} className="flex min-h-0 flex-1 flex-col">
            <div className="min-h-0 flex-1 space-y-4 overflow-y-auto pb-4">
              {apiError && <ErrorAlert error={apiError} />}

              {/* Tipo */}
              <FormField
                control={form.control}
                name="isIncome"
                render={({ field }) => (
                  <FormItem>
                    <FormLabel className="block text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">
                      Tipo
                    </FormLabel>
                    <FormControl>
                      <div className="flex gap-3">
                        <Button
                          type="button"
                          variant={field.value === false ? "destructive" : "outline"}
                          onClick={() => handleTypeChange(false)}
                          className="flex-1"
                        >
                          💸 Gasto
                        </Button>
                        <Button
                          type="button"
                          variant={field.value === true ? "success" : "outline"}
                          onClick={() => handleTypeChange(true)}
                          className="flex-1"
                        >
                          💰 Ingreso
                        </Button>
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
                    <FormLabel className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">
                      Descripción
                    </FormLabel>
                    <FormControl>
                      <Input placeholder="Ej: Alquiler, sueldo, internet..." {...field} />
                    </FormControl>
                    <FormMessage />
                  </FormItem>
                )}
              />

              {/* Cuenta */}
              <FormField
                control={form.control}
                name="accountId"
                render={({ field }) => (
                  <FormItem>
                    <FormLabel className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">
                      Cuenta
                    </FormLabel>
                    <Select
                      onValueChange={(value) => field.onChange(parseInt(value))}
                      value={field.value === 0 ? "" : field.value.toString()}
                      disabled={accountsLoading}
                    >
                      <FormControl>
                        <SelectTrigger className="w-full">
                          <SelectValue placeholder="Selecciona una cuenta" />
                        </SelectTrigger>
                      </FormControl>
                      <SelectContent position="popper" align="center">
                        {accounts.map((account) => (
                          <SelectItem key={account.id} value={account.id.toString()}>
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

              {/* Categoría */}
              <FormField
                control={form.control}
                name="categoryId"
                render={({ field }) => (
                  <FormItem>
                    <FormLabel className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">
                      Categoría
                    </FormLabel>
                    <Select
                      onValueChange={(value) => field.onChange(parseInt(value))}
                      value={field.value === 0 ? "" : field.value.toString()}
                      disabled={categoriesLoading}
                    >
                      <FormControl>
                        <SelectTrigger className="w-full">
                          <SelectValue placeholder="Selecciona una categoría" />
                        </SelectTrigger>
                      </FormControl>
                      <SelectContent position="popper" align="center">
                        {categories.map((category) => (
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

              {/* Monto */}
              <FormField
                control={form.control}
                name="plannedAmount"
                render={({ field }) => (
                  <FormItem>
                    <FormLabel className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">
                      Monto planificado
                    </FormLabel>
                    <FormControl>
                      <Input
                        type="number"
                        step="0.01"
                        min="0"
                        placeholder="0.00"
                        {...field}
                        value={getNumericInputValue(field.value, true)}
                        onChange={(event) => field.onChange(getNumericInputChangeValue(event))}
                      />
                    </FormControl>
                    <FormMessage />
                  </FormItem>
                )}
              />

              {/* Primer vencimiento */}
              <FormField
                control={form.control}
                name="firstDueDate"
                render={({ field }) => (
                  <FormItem>
                    <FormLabel className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">
                      Primer vencimiento
                    </FormLabel>
                    <FormControl>
                      <div className="relative">
                        <Input type="date" {...field} className="pr-10" />
                        <Calendar className="pointer-events-none absolute right-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
                      </div>
                    </FormControl>
                    <FormMessage />
                  </FormItem>
                )}
              />

              {dueDay !== null && (
                <p className="text-xs text-text-quaternary">
                  Se repetirá todos los meses el día {dueDay}.
                </p>
              )}
            </div>

            <DialogFooter className="shrink-0 flex-col gap-3 border-t border-border-subtle pt-4 sm:flex-row sm:justify-end">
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
                {isSubmitting ? "Guardando..." : "Crear regla"}
              </Button>
            </DialogFooter>
          </form>
        </Form>
      </DialogContent>
    </Dialog>
  );
}
