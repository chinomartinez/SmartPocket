/**
 * Barras por período, con scroll horizontal hacia atrás. Cada columna es un botón de todo el alto:
 * se elige tocando cualquier parte, sin acertarle a la barra.
 *
 * No conoce la API ni la pantalla: recibe textos y valores. El scroll, la escala, cuántas columnas
 * entran y el dibujo son internos, para poder cambiarlo por una librería.
 */

import { memo, useLayoutEffect, useRef, type KeyboardEvent } from "react";
import { cn } from "@/utils/utils";
import { getBarHeight, useBarScale } from "./useBarScale";

export interface ChartSeries {
  label: string;
  tone: "income" | "expense";
}

export interface ChartPeriod {
  id: string;
  /** Texto del eje */
  label: string;
  /** Segunda línea del eje */
  sublabel?: string;
  /** Nombre completo, para los lectores de pantalla */
  name: string;
  /** Un valor por serie, en el orden de `series` */
  values: number[];
}

interface PeriodBarChartProps {
  /** Nombre accesible del gráfico */
  title: string;
  series: ChartSeries[];
  /** Del más viejo al más nuevo */
  periods: ChartPeriod[];
  selectedId: string;
  onSelect: (id: string) => void;
  formatValue: (value: number) => string;
}

const TONE_CLASSES: Record<ChartSeries["tone"], string> = {
  income: "bg-emerald-500",
  expense: "bg-red-500",
};

export function PeriodBarChart({
  title,
  series,
  periods,
  selectedId,
  onSelect,
  formatValue,
}: PeriodBarChartProps) {
  const scrollerRef = useRef<HTMLDivElement>(null);

  const selectedIndex = periods.findIndex((period) => period.id === selectedId);
  const periodCount = periods.length;

  // Al abrir, al cambiar los períodos o el elegido y al cambiar el ancho (girar el celular), deja a
  // la vista el período elegido
  useLayoutEffect(() => {
    const scroller = scrollerRef.current;
    if (!scroller) return;

    const update = () => scrollToColumn(scroller, selectedIndex);

    update();
    const observer = new ResizeObserver(update);
    observer.observe(scroller);

    return () => observer.disconnect();
  }, [selectedIndex, periodCount]);

  // Después del efecto de arriba: la escala inicial necesita el scroll en su lugar
  const scaleMax = useBarScale(
    scrollerRef,
    periods.map((period) => period.values),
  );

  return (
    <div>
      <div className="mb-2 flex items-center justify-between gap-4 text-xs text-muted-foreground">
        {/* Con una sola serie, el título de la pantalla ya dice qué se ve */}
        <ul className="flex gap-4">
          {series.length > 1 &&
            series.map((item) => (
              <li key={item.label} className="flex items-center gap-1.5">
                <span aria-hidden className={cn("size-2.5 rounded-sm", TONE_CLASSES[item.tone])} />
                {item.label}
              </li>
            ))}
        </ul>
        {/* El monto de la línea de arriba del gráfico: avisa que la escala cambia al deslizar */}
        {scaleMax > 0 && <span>Tope: {formatValue(Math.ceil(scaleMax))}</span>}
      </div>

      <div
        ref={scrollerRef}
        role="group"
        aria-label={title}
        className="relative flex h-52 snap-x snap-mandatory overflow-x-auto overflow-y-hidden [scrollbar-color:var(--border)_transparent] [scrollbar-width:thin] md:h-64"
      >
        <PeriodColumns
          series={series}
          periods={periods}
          selectedId={selectedId}
          onSelect={onSelect}
          formatValue={formatValue}
        />
      </div>
    </div>
  );
}

type PeriodColumnsProps = Omit<PeriodBarChartProps, "title">;

/** Con memo: al deslizar cambia el texto del tope, y las columnas no tienen que renderizarse de nuevo */
const PeriodColumns = memo(function PeriodColumns({
  series,
  periods,
  selectedId,
  onSelect,
  formatValue,
}: PeriodColumnsProps) {
  return periods.map((period) => {
    const isSelected = period.id === selectedId;

    return (
      <button
        key={period.id}
        type="button"
        aria-pressed={isSelected}
        aria-label={getAccessibleName(period, series, formatValue)}
        // Una sola parada en el recorrido con Tab; entre columnas se pasa con las flechas
        tabIndex={isSelected ? 0 : -1}
        onKeyDown={moveFocusWithArrows}
        onClick={() => onSelect(period.id)}
        className={cn(
          // Entran 5 columnas en el celular y 12 en escritorio. El margen lleva a la derecha
          // a las columnas que no llegan a llenar el ancho
          "flex shrink-0 basis-1/5 cursor-pointer snap-start flex-col rounded-lg pb-1 transition-colors duration-200 first:ml-auto md:basis-1/12",
          "focus-visible:ring-2 focus-visible:ring-sp-blue-400 focus-visible:outline-none focus-visible:ring-inset",
          isSelected ? "bg-sp-blue-500/20" : "hover:bg-hover-muted",
        )}
      >
        <span className="flex w-full flex-1 items-end justify-center gap-0.5 border-y border-border px-1.5">
          {period.values.map((value, index) => (
            <span
              key={series[index].label}
              className={cn(
                "w-full max-w-6 rounded-t",
                TONE_CLASSES[series[index].tone],
                // Un monto muy chico se distingue de uno en cero
                value > 0 && "min-h-0.5",
              )}
              style={{ height: getBarHeight(value) }}
            />
          ))}
        </span>
        <span
          className={cn(
            "mt-1.5 text-xs",
            isSelected ? "font-semibold text-foreground" : "text-muted-foreground",
          )}
        >
          {period.label}
        </span>
        {period.sublabel && (
          <span className="text-[10px] text-muted-foreground">{period.sublabel}</span>
        )}
      </button>
    );
  });
});

/** "Diciembre 2026: Ingresos $ 1.000.000, Gastos $ 700.000" */
function getAccessibleName(
  period: ChartPeriod,
  series: ChartSeries[],
  formatValue: (value: number) => string,
): string {
  const values = period.values.map(
    (value, index) => `${series[index].label} ${formatValue(value)}`,
  );
  return `${period.name}: ${values.join(", ")}`;
}

/** Si la columna ya está a la vista no mueve nada; si no, la deja en el centro. */
function scrollToColumn(scroller: HTMLElement, index: number) {
  const column = scroller.children.item(index);
  if (!(column instanceof HTMLElement)) return;

  const start = column.offsetLeft;
  const end = start + column.offsetWidth;
  // offsetLeft y offsetWidth vienen redondeados
  const isVisible =
    start >= scroller.scrollLeft - 1 && end <= scroller.scrollLeft + scroller.clientWidth + 1;
  if (isVisible) return;

  scroller.scrollLeft = start - (scroller.clientWidth - column.offsetWidth) / 2;
}

function moveFocusWithArrows(event: KeyboardEvent<HTMLButtonElement>) {
  const column = event.currentTarget;
  const targets: Record<string, Element | null | undefined> = {
    ArrowLeft: column.previousElementSibling,
    ArrowRight: column.nextElementSibling,
    Home: column.parentElement?.firstElementChild,
    End: column.parentElement?.lastElementChild,
  };
  if (!(event.key in targets)) return;

  // Sin esto, la flecha también desliza el gráfico
  event.preventDefault();
  const target = targets[event.key];
  if (target instanceof HTMLElement) target.focus();
}
