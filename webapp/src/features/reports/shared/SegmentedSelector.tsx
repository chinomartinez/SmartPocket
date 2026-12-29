/**
 * Selector de una opción entre pocas, todas a la vista.
 */

import { cn } from "@/utils/utils";

interface SegmentedSelectorProps<T extends string> {
  /** Nombre accesible: qué se elige */
  label: string;
  options: { value: T; label: string }[];
  value: T;
  /** Se llama solo al elegir otra opción: tocar la que ya está elegida no hace nada */
  onChange: (value: T) => void;
}

export function SegmentedSelector<T extends string>({
  label,
  options,
  value,
  onChange,
}: SegmentedSelectorProps<T>) {
  return (
    <div
      role="group"
      aria-label={label}
      className="flex w-full gap-2 rounded-xl bg-muted/50 p-1 sm:w-fit"
    >
      {options.map((option) => (
        <button
          key={option.value}
          type="button"
          aria-pressed={value === option.value}
          onClick={() => option.value !== value && onChange(option.value)}
          className={cn(
            "flex-1 rounded-lg px-4 py-1.5 text-sm font-semibold transition-all duration-200 sm:flex-none",
            value === option.value
              ? "bg-sp-blue-500/20 text-foreground"
              : "text-text-tertiary hover:bg-hover-muted",
          )}
        >
          {option.label}
        </button>
      ))}
    </div>
  );
}
