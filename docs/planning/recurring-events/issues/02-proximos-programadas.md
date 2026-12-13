# 02: Próximos: Programadas por período

Type: enhancement
Status: ready-for-agent

**What to build:** En la sección Recurrentes, la pestaña **Próximos** muestra lo que viene de todas las reglas en el período elegido, contado desde hoy. Todavía no se guarda ninguna ocurrencia: todo lo que se ve es Programada. La pestaña **Reglas** muestra por ahora la lista existente.

Introduce la **línea de tiempo de una regla**: la función pura que combina el calendario con las ocurrencias guardadas (vacías en este ticket) y que usan Próximos, el detalle y el dashboard.

**Blocked by:** 01 — Adaptar lo hecho a "Comienza el".

- [x] Pestañas Próximos y Reglas dentro de Recurrentes (H29).
- [x] Función pura de línea de tiempo: dada una regla, sus ocurrencias guardadas y hoy, devuelve cada ocurrencia con su estado. Una fecha del calendario igual o posterior a hoy y sin ocurrencia guardada es Programada.
- [x] Consulta de Próximos: recibe la fecha "hasta" del período y los filtros (tipo, cuenta, categoría, texto) y devuelve las ocurrencias desde hoy hasta esa fecha, identificadas por regla + vencimiento.
- [x] Filtro de período propio de Próximos: Hoy / Próximos 7, 30, 90, 180 y 365 días / Personalizado (solo la fecha "hasta", sin límite), por defecto Próximos 7 días, siempre desde hoy y contando hoy. Además, filtros de tipo, cuenta, categoría y búsqueda.
- [x] Cada fila muestra el ícono y el color de la categoría, la descripción, la cuenta, la fecha, el monto planificado, la etiqueta "Programada" (slate) y los días que faltan, ordenadas por fecha.
- [x] Estado vacío cuando no hay nada en el período.
- [x] Tests: línea de tiempo (función pura), consulta de Próximos (integración con hoy fijo), service del frontend.

Spec: `../spec.md`.
