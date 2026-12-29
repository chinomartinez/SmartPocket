/**
 * Selector de la agrupación de Reportes: por mes o por año.
 */

import type { ReportGrouping } from "@/api/services/reports/reportTypes";
import { SegmentedSelector } from "../shared/SegmentedSelector";

const OPTIONS: { value: ReportGrouping; label: string }[] = [
  { value: "Month", label: "Mes" },
  { value: "Year", label: "Año" },
];

interface GroupingSelectorProps {
  value: ReportGrouping;
  onChange: (grouping: ReportGrouping) => void;
}

export function GroupingSelector({ value, onChange }: GroupingSelectorProps) {
  return (
    <SegmentedSelector label="Ver por" options={OPTIONS} value={value} onChange={onChange} />
  );
}
