/**
 * Selector de categoría con su ícono. Va dentro de un FormItem.
 */

import type { CategoryGetDTO } from "@/api/services/categories/categoryTypes";
import { IconBox } from "@/components/iconBoxes/IconBox";
import { FormControl } from "@/components/ui/form";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";

interface CategorySelectProps {
  categories: CategoryGetDTO[];
  /** 0: ninguna elegida */
  value: number;
  onChange: (categoryId: number) => void;
  disabled?: boolean;
}

export function CategorySelect({ categories, value, onChange, disabled }: CategorySelectProps) {
  return (
    <Select
      onValueChange={(selected) => onChange(parseInt(selected))}
      value={value === 0 ? "" : value.toString()}
      disabled={disabled}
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
              <IconBox icon={category.icon} size="xs" shape="rounded" backgroundOpacity={20} />
              <span>{category.name}</span>
            </div>
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  );
}
