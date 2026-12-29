/**
 * Desglose del período elegido: los gastos o los ingresos repartidos por categoría, de mayor a menor.
 */

import type { ReportBreakdownRequest, ReportGroup } from "@/api/services/reports/reportTypes";
import { useReportBreakdown } from "@/api/services/reports/useReports";
import { IconBox } from "@/components/iconBoxes/IconBox";
import { Skeleton } from "@/components/ui/skeleton";
import { formatCurrency, formatPercent } from "@/utils/formatters";
import { cn } from "@/utils/utils";
import { ReportLoadError } from "../shared/ReportLoadError";
import { SegmentedSelector } from "../shared/SegmentedSelector";
import { getBreakdownRows, type BreakdownRow } from "./reportBreakdown";

type BreakdownType = "expense" | "income";

const TYPE_OPTIONS: { value: BreakdownType; label: string }[] = [
  { value: "expense", label: "Gastos" },
  { value: "income", label: "Ingresos" },
];

interface BreakdownProps {
  request: ReportBreakdownRequest;
  periodName: string;
  currencyCode: string;
  onChangeIsIncome: (isIncome: boolean) => void;
  onSelectGroup: (group: ReportGroup) => void;
}

export function Breakdown({
  request,
  periodName,
  currencyCode,
  onChangeIsIncome,
  onSelectGroup,
}: BreakdownProps) {
  const { isIncome } = request;
  const { data: groups, error } = useReportBreakdown(request);

  return (
    <section
      aria-label={`Desglose de ${periodName}`}
      className="glass-card rounded-2xl p-4 md:p-6"
    >
      <div className="mb-4 flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <h2 className="text-base font-semibold text-foreground">Por categoría</h2>
        <SegmentedSelector
          label="Tipo del desglose"
          options={TYPE_OPTIONS}
          value={isIncome ? "income" : "expense"}
          onChange={(type) => onChangeIsIncome(type === "income")}
        />
      </div>

      {groups && groups.length > 0 && (
        <ul className="space-y-1">
          {getBreakdownRows(groups).map((row) => (
            <BreakdownItem
              key={row.key}
              row={row}
              isIncome={isIncome}
              currencyCode={currencyCode}
              onSelect={() => onSelectGroup(row.group)}
            />
          ))}
        </ul>
      )}
      {groups?.length === 0 && (
        <p className="py-6 text-center text-sm text-muted-foreground">
          {isIncome ? "No hay ingresos" : "No hay gastos"} en este período.
        </p>
      )}
      {!groups && (error ? <ReportLoadError error={error} /> : <BreakdownSkeleton />)}
    </section>
  );
}

interface BreakdownItemProps {
  row: BreakdownRow;
  isIncome: boolean;
  currencyCode: string;
  onSelect: () => void;
}

function BreakdownItem({ row, isIncome, currencyCode, onSelect }: BreakdownItemProps) {
  return (
    <li>
      <button
        type="button"
        onClick={onSelect}
        className={cn(
          // El margen negativo alinea el contenido con el título; el fondo sobresale
          "-mx-2 flex w-[calc(100%+1rem)] cursor-pointer items-center gap-3 rounded-lg p-2 text-left transition-colors duration-200 hover:bg-hover-muted",
          "focus-visible:ring-2 focus-visible:ring-sp-blue-400 focus-visible:outline-none",
        )}
      >
        <IconBox icon={row.icon} size="sm" className="shrink-0" />
        <div className="min-w-0 flex-1">
          <div className="flex items-baseline justify-between gap-3 text-sm">
            <span className="truncate font-medium text-foreground">{row.title}</span>
            <span className="shrink-0 font-semibold text-foreground">
              {formatCurrency(row.amount, currencyCode)}
            </span>
          </div>
          <div className="mt-1.5 flex items-center gap-3">
            {/* Repite el porcentaje de al lado: el lector de pantalla no la necesita */}
            <div aria-hidden className="h-2 flex-1 overflow-hidden rounded-full bg-muted">
              <div
                className={cn(
                  // Un monto muy chico se sigue viendo
                  "h-full min-w-1 rounded-full",
                  isIncome ? "bg-emerald-500" : "bg-red-500",
                )}
                style={{ width: `${(row.ratio ?? 0) * 100}%` }}
              />
            </div>
            <span className="w-14 shrink-0 text-right text-xs text-muted-foreground tabular-nums">
              {formatPercent(row.ratio)}
            </span>
          </div>
        </div>
      </button>
    </li>
  );
}

function BreakdownSkeleton() {
  return (
    <div className="space-y-4">
      {[1, 2, 3, 4].map((item) => (
        <Skeleton key={item} className="h-10 rounded-xl" />
      ))}
    </div>
  );
}
