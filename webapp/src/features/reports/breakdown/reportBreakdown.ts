/**
 * Desglose: cómo se muestra cada grupo y qué parte del total es.
 */

import type { ReportBreakdownGroupDTO, ReportGroup } from "@/api/services/reports/reportTypes";
import type { IconDTO } from "@/api/services/shared/sharedTypes";
import {
  STATEMENT_PAYMENT_ICON,
  TRANSFER_ICON,
} from "@/components/transactionRow/transactionRowDisplay";
import { getRatio } from "../shared/reportAmounts";

export interface GroupDisplay {
  title: string;
  icon: IconDTO;
}

const FIXED_GROUP_DISPLAYS: Record<Exclude<ReportGroup["kind"], "Category">, GroupDisplay> = {
  Transfers: { title: "Transferencias", icon: TRANSFER_ICON },
  CreditCard: { title: "Tarjeta de crédito", icon: STATEMENT_PAYMENT_ICON },
};

export interface BreakdownRow extends GroupDisplay {
  /** Clase del grupo y, si es una categoría, su id */
  key: string;
  group: ReportGroup;
  amount: number;
  /** Proporción sobre el total de los grupos, que es el del tipo elegido */
  ratio: number | null;
}

/**
 * Arma las filas en el orden en que vienen los grupos: de mayor a menor monto.
 */
export function getBreakdownRows(groups: ReportBreakdownGroupDTO[]): BreakdownRow[] {
  const total = groups.reduce((sum, group) => sum + group.amount, 0);

  return groups.map((dto) => ({
    ...getGroupRow(dto),
    amount: dto.amount,
    ratio: getRatio(dto.amount, total),
  }));
}

function getGroupRow(
  dto: ReportBreakdownGroupDTO,
): Pick<BreakdownRow, "key" | "group" | "title" | "icon"> {
  if (dto.kind === "Category") {
    const { id, name, icon } = dto.category;
    return {
      key: `${dto.kind}-${id}`,
      group: { kind: dto.kind, categoryId: id },
      title: name,
      icon,
    };
  }

  return { key: dto.kind, group: { kind: dto.kind }, ...FIXED_GROUP_DISPLAYS[dto.kind] };
}

/**
 * Cómo se muestra un grupo elegido, que en la URL va sin su nombre. No está si es una categoría que no
 * existe o si las categorías todavía no llegaron.
 */
export function findGroupDisplay(
  group: ReportGroup,
  categories: { id: number; name: string; icon: IconDTO }[] | undefined,
): GroupDisplay | undefined {
  if (group.kind !== "Category") return FIXED_GROUP_DISPLAYS[group.kind];

  const category = categories?.find(({ id }) => id === group.categoryId);
  return category && { title: category.name, icon: category.icon };
}
