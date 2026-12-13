# ADR-0004 — Ocurrencias guardadas al vencer o al resolverse

- **Estado:** Aceptado
- **Fecha:** 2026-12-13
- **Reemplaza:** ADR-0001
- **Contexto:** revisión del diseño de transacciones recurrentes (`docs/planning/recurring-events/revision-diseno.md`).

Las ocurrencias de una regla se guardan cuando vencen o cuando el usuario las resuelve por adelantado; el resto del futuro se calcula desde el patrón y no se guarda. Lo guardado no cambia al editar la regla, ni siquiera una Pendiente: cada ocurrencia conserva la copia de la plantilla que tenía al guardarse, y editar la regla solo cambia las Programadas. Se eligió así para que el historial sea un hecho (lo que ya sucedió no se reescribe) y para poder confirmar u omitir por adelantado sin guardar el calendario completo.

## Consecuencias

- Hay filas con fecha futura: las resueltas por adelantado. Deshacer una de ellas borra la fila y vuelve a ser Programada; si la regla ya no genera esa fecha, desaparece.
- Una ocurrencia guardada se identifica por regla + vencimiento (una por día). Si el patrón vuelve a caer en esa fecha, se conserva la guardada y cuenta para el fin.
- El tipo (ingreso o gasto) sale de la categoría; no se guarda en la regla. Al confirmar o editar la transacción, la categoría solo se cambia por una del mismo tipo.
- No hay estados de omisión automáticos: toda omisión la hace el usuario, así que no se guarda un motivo de omisión.
- La transacción de una ocurrencia confirmada se edita solo desde la ocurrencia. Al eliminar la regla, el usuario elige conservar las transacciones como normales o eliminarlas.

## Opciones consideradas

- **Pendientes que siguen a la plantilla (ADR-0001).** Se descartó: la Pendiente cambiaba sola al editar la regla y el usuario no veía lo que había estado previsto.
- **Calendario completo guardado.** Se descartó de nuevo: obliga a regenerar filas futuras en cada edición. Solo se guarda lo que el usuario tocó.
- **Cambio de patrón con "período" y omisión `Superseded` (ADR-0001).** Se descartó: lo guardado queda como está y el usuario decide qué hacer con cada ocurrencia.
