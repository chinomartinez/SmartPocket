# 14: Cuenta o categoría eliminada

Type: enhancement
Status: wontfix

**Postergado (18/12/2026, decisión del usuario):** se hace después de unir recurrentes a `main`, como parte del patrón común para eliminar cuentas y categorías (H8), porque también afecta a tarjetas, transacciones y otras partes. Está en la "Deuda conocida" de `docs/planning/roadmap.md`. Cuando se diseñe ese patrón, se revisa este ticket antes de pasarlo de nuevo a `ready-for-agent`.

**What to build:** Al eliminar una cuenta o una categoría que usa una regla activa, se avisa cuántas reglas se van a cancelar y se cancelan. Lo vencido se sigue pudiendo confirmar eligiendo otra cuenta o categoría (H7, C14).

**Blocked by:** 04 — Confirmar una ocurrencia; 12 — Cancelar y volver a activar.

- [ ] La información de la cuenta y de la categoría, o una consulta propia, incluye la cantidad de reglas activas que la usan; el diálogo de eliminación lo muestra.
- [ ] Eliminar la cuenta o la categoría cancela esas reglas, con fecha de cancelación hoy.
- [ ] En el diálogo de ocurrencia, si la cuenta o la categoría de la copia fue eliminada, el campo aparece vacío, con el aviso "La cuenta original fue eliminada" o "La categoría original fue eliminada", y hay que elegir otra del mismo tipo.
- [ ] Si la categoría de la copia fue eliminada, no se controla que la elegida sea del mismo tipo (no se conoce el tipo de la eliminada). La solución de fondo está en la "Deuda conocida" del roadmap (observaciones-pendientes.md, punto 7).
- [ ] Volver a activar una regla con cuenta o categoría eliminada no se guarda hasta elegir otra que exista.
- [ ] Tests de integración: eliminar una cuenta y una categoría con reglas activas, confirmar una Vencida con cuenta eliminada y volver a activar una regla.

Spec: `../spec.md`.

## Comments

**21/12/2026:** se reemplaza por la regla "una cuenta o una categoría en uso no se puede eliminar" (decisión del usuario). Una regla o la copia de una ocurrencia cuentan como uso, así que no hay reglas que cancelar ni copias con una cuenta o categoría eliminada. Ver "Cuenta o categoría eliminada" en la "Deuda conocida" de `docs/planning/roadmap.md`.
