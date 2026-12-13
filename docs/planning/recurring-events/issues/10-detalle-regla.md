# 10: Detalle de la regla

Type: enhancement
Status: ready-for-agent

**What to build:** Cada regla tiene su propia página ("Recurrentes › Netflix"), con link desde Próximos y desde Reglas. Muestra los datos de la regla, sus Vencidas con "Omitir todas las vencidas", sus próximas fechas y el historial con filtro de período (H30, C11).

**Blocked by:** 03 — Ocurrencias al vencer.

- [ ] Ruta propia para el detalle y links desde Próximos y desde la pestaña Reglas.
- [ ] Encabezado con los datos de la regla, el patrón, "Comienza el", el fin, el estado y el sello "Autoconfirmación".
- [ ] Vencidas de la regla con sus acciones y "Omitir todas las vencidas", que pasa a Omitida todas las Pendientes con fecha anterior a hoy.
- [ ] Próximas fechas: las primeras 5 desde hoy, más cualquier ocurrencia resuelta por adelantado que quede más lejos, en su lugar y con su etiqueta.
- [ ] Historial: lo que tiene fecha anterior a hoy (Confirmadas y Omitidas), con el mismo filtro de período que Transacciones, el monto real y "Confirmada por".
- [ ] El detalle devuelve la cantidad de pagos registrados, para la advertencia de eliminar (ticket 13).
- [ ] Tests de integración: consultas de detalle e historial, y "Omitir todas las vencidas".

Spec: `../spec.md`.
