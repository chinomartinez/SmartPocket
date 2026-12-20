# 09: Pestaña Reglas

Type: enhancement
Status: ready-for-agent

**What to build:** La pestaña **Reglas** muestra todas las reglas con su estado: Activa si le queda algo por resolver, Finalizada si no (C7). Se ve en grilla en desktop y en tarjetas en mobile, con filtros. La regla Cancelada aparece cuando exista cancelar (ticket 12).

**Blocked by:** 03 — Ocurrencias al vencer.

- [x] El estado de la regla se calcula con la línea de tiempo: Cancelada si tiene fecha de cancelación; si no, Activa si le queda alguna Programada o Pendiente; si no, Finalizada. Un pago único resuelto por adelantado ya está Finalizada.
- [x] El listado de reglas devuelve el estado, el tipo, la próxima ocurrencia y la cantidad de vencidas. La próxima ocurrencia es lo de hoy sin resolver o la Programada más cercana, nunca una Vencida (corregido el 19/12/2026).
- [x] Grilla en desktop y tarjetas en mobile, con la descripción, la cuenta, la categoría, el monto, el patrón, la próxima ocurrencia, la cantidad de vencidas y el estado. Las vencidas van en su propia columna en desktop y como badge al lado del estado en mobile (19/12/2026).
- [x] Filtros de estado, tipo, cuenta, categoría y búsqueda.
- [x] Acción crear. Ver el detalle se agrega en el ticket 10, junto con la página (decisión del 16/12/2026, en el registro de decisiones); editar, cancelar y eliminar se agregan en sus tickets.
- [x] Tests: estado de la regla (función pura) y consulta del listado (integración).

Spec: `../spec.md`.
