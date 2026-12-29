/**
 * Panel de la categoría elegida, con su monto en el período, y la vuelta a todas las categorías.
 */

import { useEffect } from "react";
import { ArrowLeftIcon } from "@heroicons/react/24/outline";
import { useCategories } from "@/api/services/categories/useCategories";
import type { ReportGroupSelection } from "@/api/services/reports/reportTypes";
import { IconBox } from "@/components/iconBoxes/IconBox";
import { Skeleton } from "@/components/ui/skeleton";
import { formatCurrency } from "@/utils/formatters";
import { cn } from "@/utils/utils";
import { ReportLoadError } from "../shared/ReportLoadError";
import { findGroupDisplay } from "./reportBreakdown";

interface SelectedGroupProps {
  selection: ReportGroupSelection;
  /** Sin el período y el monto, se están cargando o no se pudieron cargar */
  periodName: string | undefined;
  amount: number | undefined;
  /** El período y el monto no se pudieron cargar: queda la categoría, y el error se muestra debajo */
  hasFailed: boolean;
  currencyCode: string;
  onClear: () => void;
  /** La categoría de la URL no existe o es del otro tipo */
  onNotFound: () => void;
}

export function SelectedGroup({
  selection: { group, isIncome },
  periodName,
  amount,
  hasFailed,
  currencyCode,
  onClear,
  onNotFound,
}: SelectedGroupProps) {
  const { data: categories, isFetching, error } = useCategories(isIncome);
  const display = findGroupDisplay(group, categories);

  // Espera los datos al día, porque los de la caché pueden no tener una categoría nueva
  const isNotFound = !!categories && !isFetching && !display;
  useEffect(() => {
    if (isNotFound) onNotFound();
  }, [isNotFound, onNotFound]);

  // Si las categorías no se pudieron cargar, el monto se muestra igual
  const categoriesError = display ? null : error;
  const title = display?.title ?? (categoriesError ? "Categoría elegida" : null);

  return (
    <div className="space-y-3">
      <button
        type="button"
        onClick={onClear}
        className="-ml-2 flex cursor-pointer items-center gap-2 rounded-lg px-2 py-1.5 text-sm font-medium text-text-tertiary transition-colors duration-200 hover:bg-hover-muted focus-visible:ring-2 focus-visible:ring-sp-blue-400 focus-visible:outline-none"
      >
        <ArrowLeftIcon className="h-4 w-4" aria-hidden="true" />
        Todas las categorías
      </button>

      <section
        aria-label="Categoría elegida"
        className="glass-card flex items-center gap-3 rounded-2xl p-4 md:p-6"
      >
        {title && (amount !== undefined || hasFailed) ? (
          <>
            {display && <IconBox icon={display.icon} size="sm" className="shrink-0" />}
            <div className="min-w-0 flex-1">
              <h2 className="text-base font-semibold wrap-break-word text-foreground">{title}</h2>
              {periodName && <p className="text-sm text-muted-foreground">{periodName}</p>}
            </div>
            {amount !== undefined && (
              <p
                className={cn(
                  "shrink-0 text-lg font-bold sm:text-xl md:text-2xl",
                  isIncome ? "text-emerald-400" : "text-red-400",
                )}
              >
                {formatCurrency(amount, currencyCode)}
              </p>
            )}
          </>
        ) : (
          <Skeleton className="h-11 w-full rounded-xl" />
        )}
      </section>

      {/* Si también falló la evolución, alcanza con su error */}
      {categoriesError && !hasFailed && <ReportLoadError error={categoriesError} />}
    </div>
  );
}
