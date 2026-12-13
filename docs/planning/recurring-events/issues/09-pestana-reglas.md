# 09: Pestaña Reglas

Type: enhancement
Status: ready-for-agent

**What to build:** La pestaña **Reglas** muestra todas las reglas con su estado: Activa si le queda algo por resolver, Finalizada si no (C7). Se ve en grilla en desktop y en tarjetas en mobile, con filtros. La regla Cancelada aparece cuando exista cancelar (ticket 12).

**Blocked by:** 03 — Ocurrencias al vencer.

- [ ] El estado de la regla se calcula con la línea de tiempo: Cancelada si tiene fecha de cancelación; si no, Activa si le queda alguna Programada o Pendiente; si no, Finalizada. Un pago único resuelto por adelantado ya está Finalizada.
- [ ] El listado de reglas devuelve el estado, el tipo, el próximo vencimiento y la cantidad de vencidas.
- [ ] Grilla en desktop y tarjetas en mobile, con la descripción, la cuenta, la categoría, el monto, el patrón, el próximo vencimiento y el estado.
- [ ] Filtros de estado, tipo, cuenta, categoría y búsqueda.
- [ ] Acciones crear y ver detalle; editar, cancelar y eliminar se agregan en sus tickets.
- [ ] Tests: estado de la regla (función pura) y consulta del listado (integración).

Spec: `../spec.md`.
