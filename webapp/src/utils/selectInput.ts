/**
 * Cambio de un Select cuyo valor es un id. El Select avisa un cambio a "" si se monta justo cuando
 * llegan los valores del formulario. Se ignora: ninguna opción es vacía y borraría el id cargado.
 */
export function handleIdSelectChange(value: string, onChange: (id: number) => void) {
  if (value !== "") onChange(Number(value));
}
