/**
 * AmountInput Component
 * Campo de monto con separador de miles. Recibe y devuelve números; vacío es undefined.
 */

import { useLayoutEffect, useRef, useState, type ChangeEvent, type ComponentProps } from "react";
import { Input } from "@/components/ui/input";
import { formatAmountText, formatTypedAmount, parseAmountText } from "@/utils/amountInput";

interface AmountInputProps
  extends Omit<ComponentProps<typeof Input>, "type" | "value" | "onChange" | "defaultValue"> {
  value: number | undefined;
  onChange: (value: number | undefined) => void;
  /** Muestra vacío el cero inicial */
  blankZero?: boolean;
  allowNegative?: boolean;
}

export function AmountInput({
  value,
  onChange,
  onBlur,
  blankZero = false,
  allowNegative = false,
  ...props
}: AmountInputProps) {
  const [draft, setDraft] = useState(() => ({ text: formatAmountText(value, blankZero), value }));
  const pendingCaret = useRef<{ input: HTMLInputElement; position: number } | null>(null);

  // El valor cambió desde afuera: la calculadora, los datos que llegaron o un reset del formulario
  if (!Object.is(draft.value, value)) {
    setDraft({ text: formatAmountText(value, blankZero), value });
  }

  // Al dar formato cambia el largo del texto y el navegador mandaría el cursor al final
  useLayoutEffect(() => {
    if (!pendingCaret.current) return;
    const { input, position } = pendingCaret.current;
    pendingCaret.current = null;
    input.setSelectionRange(position, position);
  }, [draft]);

  const handleChange = (event: ChangeEvent<HTMLInputElement>) => {
    const input = event.target;
    const { text, caret } = formatTypedAmount(
      draft.text,
      input.value,
      input.selectionStart ?? input.value.length,
      allowNegative,
    );
    const nextValue = parseAmountText(text);

    pendingCaret.current = { input, position: caret };
    setDraft({ text, value: nextValue });
    onChange(nextValue);
  };

  return (
    <Input
      placeholder="0,00"
      autoComplete="off"
      {...props}
      type="text"
      inputMode="decimal"
      value={draft.text}
      onChange={handleChange}
      onBlur={(event) => {
        setDraft((prev) => ({ ...prev, text: formatAmountText(prev.value, blankZero) }));
        onBlur?.(event);
      }}
    />
  );
}
