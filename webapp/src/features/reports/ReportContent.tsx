/**
 * Contenido de Reportes para las cuentas elegidas: la evolución por mes o por año, y el resumen y el
 * desglose del período elegido. Con una categoría elegida, la evolución es la suya y debajo van sus
 * transacciones del período.
 */

import { useEffect, useRef } from "react";
import type {
  ReportEvolutionPeriodDTO,
  ReportGroup,
  ReportGrouping,
  ReportGroupSelection,
} from "@/api/services/reports/reportTypes";
import { useReportEvolution } from "@/api/services/reports/useReports";
import { Skeleton } from "@/components/ui/skeleton";
import { formatCurrency } from "@/utils/formatters";
import type { ReportAccounts } from "./accounts/reportAccounts";
import { Breakdown } from "./breakdown/Breakdown";
import { GroupTransactions } from "./breakdown/GroupTransactions";
import { SelectedGroup } from "./breakdown/SelectedGroup";
import { PeriodBarChart, type ChartSeries } from "./chart/PeriodBarChart";
import { GroupingSelector } from "./evolution/GroupingSelector";
import { PeriodSummary } from "./evolution/PeriodSummary";
import {
  findSelectedPeriod,
  formatPeriodName,
  formatPeriodShort,
  isPeriodOutOfRange,
} from "./evolution/reportPeriods";
import { ReportLoadError } from "./shared/ReportLoadError";
import { ReportMessage } from "./shared/ReportMessage";
import { useReportUrlState } from "./useReportUrlState";

const INCOME_SERIES: ChartSeries = { label: "Ingresos", tone: "income" };
const EXPENSE_SERIES: ChartSeries = { label: "Gastos", tone: "expense" };

export function ReportContent({ currencyCode, accountIds }: ReportAccounts) {
  const {
    grouping,
    period,
    isIncome,
    group,
    setGrouping,
    setPeriod,
    setIsIncome,
    selectGroup,
    leaveGroup,
    removeGroup,
  } = useReportUrlState();
  const selection = group ? { group, isIncome } : undefined;
  const { data: periods, error, isFetching } = useReportEvolution({
    accountIds,
    grouping,
    selection,
  });
  const selected = periods && findSelectedPeriod(periods, period);
  const contentRef = useRef<HTMLDivElement>(null);

  // Con otras cuentas el rango puede ser más corto: si el período quedó afuera, se quita de la URL y
  // queda elegido el actual. Espera los datos al día, porque los de la caché pueden tener otro rango
  const mustResetPeriod = !!periods && !isFetching && isPeriodOutOfRange(periods, period);
  useEffect(() => {
    if (mustResetPeriod) setPeriod(null);
  }, [mustResetPeriod, setPeriod]);

  if (periods?.length === 0) {
    return (
      <ReportMessage
        title="No hay transacciones"
        description="Cuando registres ingresos o gastos, vas a ver acá su evolución."
      />
    );
  }

  // El botón que se tocó desaparece y el desglose queda debajo del gráfico: el foco y la vista pasan
  // al principio, donde están la categoría y sus barras
  const showStart = () => {
    contentRef.current?.focus({ preventScroll: true });
    contentRef.current?.scrollIntoView();
  };

  const handleSelectGroup = (next: ReportGroup) => {
    selectGroup(next);
    showStart();
  };

  const handleLeaveGroup = () => {
    leaveGroup();
    showStart();
  };

  const periodName = selected && formatPeriodName(selected.periodStart, grouping);

  // El selector queda siempre montado: si se quitara mientras carga, se perdería el foco del teclado
  return (
    <div
      ref={contentRef}
      tabIndex={-1}
      className="scroll-mt-4 space-y-4 outline-none md:space-y-6"
    >
      <GroupingSelector value={grouping} onChange={setGrouping} />

      {selection && (
        <SelectedGroup
          selection={selection}
          periodName={periodName}
          amount={isIncome ? selected?.income : selected?.expense}
          currencyCode={currencyCode}
          hasFailed={!periods && !!error}
          onClear={handleLeaveGroup}
          onNotFound={removeGroup}
        />
      )}

      {selected && periodName && (
        <>
          <Evolution
            periods={periods}
            grouping={grouping}
            selection={selection}
            selectedPeriodStart={selected.periodStart}
            onSelectPeriod={setPeriod}
            currencyCode={currencyCode}
          />
          {selection ? (
            <GroupTransactions
              request={{ accountIds, grouping, periodStart: selected.periodStart, ...selection }}
              periodName={periodName}
            />
          ) : (
            <>
              <PeriodSummary
                periodName={periodName}
                income={selected.income}
                expense={selected.expense}
                currencyCode={currencyCode}
              />
              <Breakdown
                request={{ accountIds, grouping, periodStart: selected.periodStart, isIncome }}
                periodName={periodName}
                currencyCode={currencyCode}
                onChangeIsIncome={setIsIncome}
                onSelectGroup={handleSelectGroup}
              />
            </>
          )}
        </>
      )}
      {!periods && (error ? <ReportLoadError error={error} /> : <EvolutionSkeleton />)}
    </div>
  );
}

interface EvolutionProps {
  periods: ReportEvolutionPeriodDTO[];
  grouping: ReportGrouping;
  /** La categoría elegida: con ella hay una sola serie, la de su tipo */
  selection?: ReportGroupSelection;
  selectedPeriodStart: string;
  /** null para el actual */
  onSelectPeriod: (period: string | null) => void;
  currencyCode: string;
}

function Evolution({
  periods,
  grouping,
  selection,
  selectedPeriodStart,
  onSelectPeriod,
  currencyCode,
}: EvolutionProps) {
  const handleSelect = (periodStart: string) => {
    // El actual no se escribe en la URL: es el inicial
    onSelectPeriod(periodStart === periods.at(-1)?.periodStart ? null : periodStart);
  };

  const selectedSeries = selection && (selection.isIncome ? INCOME_SERIES : EXPENSE_SERIES);
  const series = selectedSeries ? [selectedSeries] : [INCOME_SERIES, EXPENSE_SERIES];
  const what = selectedSeries
    ? `${selectedSeries.label} de la categoría elegida`
    : "Ingresos y gastos";

  return (
    <div className="glass-card rounded-2xl p-4 md:p-6">
      <PeriodBarChart
        title={`${what} por ${grouping === "Month" ? "mes" : "año"}`}
        series={series}
        periods={periods.map((period) => ({
          id: period.periodStart,
          name: formatPeriodName(period.periodStart, grouping),
          ...formatPeriodShort(period.periodStart, grouping),
          values: series.map(({ tone }) => period[tone]),
        }))}
        selectedId={selectedPeriodStart}
        onSelect={handleSelect}
        formatValue={(value) => formatCurrency(value, currencyCode)}
      />
    </div>
  );
}

export function ReportContentSkeleton() {
  return (
    <div className="space-y-4 md:space-y-6">
      <Skeleton className="h-10 w-full rounded-xl sm:w-40" />
      <EvolutionSkeleton />
    </div>
  );
}

function EvolutionSkeleton() {
  return (
    <>
      <Skeleton className="h-66 rounded-2xl md:h-82" />
      <Skeleton className="h-42 rounded-2xl sm:h-34" />
    </>
  );
}
