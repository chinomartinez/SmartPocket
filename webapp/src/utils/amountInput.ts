/**
 * Texto de los campos de monto: punto para los miles y coma para los centavos ("1.234,50").
 * El formulario sigue trabajando con números; esto es solo lo que se ve y se escribe.
 */

const MAX_INTEGER_DIGITS = 12;
const MAX_DECIMALS = 2;

export interface AmountText {
  text: string;
  /** Posición del cursor después de dar formato */
  caret: number;
}

/**
 * Texto de un monto guardado. Los centavos se muestran solo si hay, para no estorbar al editar.
 */
export function formatAmountText(value: number | undefined, blankZero = false): string {
  if (value === undefined || Number.isNaN(value) || (blankZero && value === 0)) return "";

  const hasCents = Math.round(Math.abs(value) * 100) % 100 !== 0;

  return new Intl.NumberFormat("es-AR", {
    minimumFractionDigits: hasCents ? MAX_DECIMALS : 0,
    maximumFractionDigits: MAX_DECIMALS,
  }).format(value);
}

/**
 * Número de un texto con formato. Sin ningún dígito devuelve undefined.
 */
export function parseAmountText(text: string): number | undefined {
  if (!/\d/.test(text)) return undefined;
  return Number(text.replaceAll(".", "").replace(",", "."));
}

/**
 * Da formato a lo que quedó en el campo después de escribir, borrar o pegar.
 * El punto recién escrito es la coma decimal: hay teclados de celular que solo ofrecen el punto.
 */
export function formatTypedAmount(
  previousText: string,
  typedText: string,
  typedCaret: number,
  allowNegative = false,
): AmountText {
  const insertedLength = getInsertedLength(previousText, typedText, typedCaret);
  const insertedStart = typedCaret - insertedLength;

  const before = typedText.slice(0, insertedStart).replaceAll(".", "");
  const after = typedText.slice(typedCaret).replaceAll(".", "");
  const inserted = normalizeInserted(typedText.slice(insertedStart, typedCaret));
  const hasComma = before.includes(",") || after.includes(",");

  const beforeCaret = before + (hasComma ? inserted.replaceAll(",", "") : inserted);

  return toAmountText(beforeCaret, after, allowNegative);
}

/** Cuántos caracteres antes del cursor son nuevos */
function getInsertedLength(previousText: string, typedText: string, typedCaret: number): number {
  const suffixLength = typedText.length - typedCaret;
  const maxPrefix = Math.min(typedCaret, previousText.length);
  let prefix = 0;

  while (prefix < maxPrefix && previousText[prefix] === typedText[prefix]) prefix++;

  // Al escribir un carácter igual al que sigue, el comienzo en común lo cuenta como si ya estuviera
  const previousBeforeSuffix = Math.max(0, previousText.length - suffixLength);
  return typedCaret - Math.min(prefix, previousBeforeSuffix);
}

/** Deja un solo separador decimal, la coma, en lo que se escribió o se pegó */
function normalizeInserted(inserted: string): string {
  const separators = inserted.match(/[.,]/g) ?? [];
  if (separators.length === 0) return inserted;

  const lastIndex = Math.max(inserted.lastIndexOf("."), inserted.lastIndexOf(","));
  const last = inserted[lastIndex];
  const digitsAfter = inserted.slice(lastIndex + 1).replace(/\D/g, "").length;
  const isRepeated = separators.filter((separator) => separator === last).length > 1;
  const isThousands =
    isRepeated || (last === "." && separators.length === 1 && digitsAfter === 3);

  if (isThousands) return inserted.replace(/[.,]/g, "");

  const integerPart = inserted.slice(0, lastIndex).replace(/[.,]/g, "");
  return `${integerPart},${inserted.slice(lastIndex + 1)}`;
}

function toAmountText(beforeCaret: string, afterCaret: string, allowNegative: boolean): AmountText {
  const all = beforeCaret + afterCaret;
  const sign = allowNegative && all.trimStart().startsWith("-") ? "-" : "";
  const [rawInteger, ...rawDecimals] = all.replace(/[^\d,]/g, "").split(",");
  const hasComma = rawDecimals.length > 0;

  const trimmed = rawInteger.replace(/^0+(?=\d)/, "");
  const removedZeros = rawInteger.length - trimmed.length;
  const integer = trimmed.slice(0, MAX_INTEGER_DIGITS) || (hasComma ? "0" : "");
  const decimals = rawDecimals.join("").slice(0, MAX_DECIMALS);

  const text =
    sign + integer.replace(/\B(?=(\d{3})+$)/g, ".") + (hasComma ? `,${decimals}` : "");

  // El cursor queda después de los mismos dígitos que tenía antes
  const addedZero = hasComma && trimmed === "" ? 1 : 0;
  const keptBefore =
    beforeCaret.replace(/[^\d,]/g, "").length - removedZeros + addedZero + sign.length;

  return { text, caret: getCaret(text, Math.max(sign.length, keptBefore)) };
}

function getCaret(text: string, charactersBefore: number): number {
  let caret = 0;
  let counted = 0;

  while (caret < text.length && counted < charactersBefore) {
    if (text[caret] !== ".") counted++;
    caret++;
  }

  return caret;
}
