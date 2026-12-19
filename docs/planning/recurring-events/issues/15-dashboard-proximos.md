# 15: Dashboard con datos reales

Type: enhancement
Status: ready-for-agent

**What to build:** El widget de próximos del dashboard deja los datos de ejemplo y muestra hasta 5 reglas activas de la cuenta elegida, cada una con lo de hoy sin resolver o lo próximo programado, la cantidad de vencidas, confirmar rápido y links al detalle de la regla y a la página completa.

**Blocked by:** 04 — Confirmar una ocurrencia; 10 — Detalle de la regla.

- [x] Consulta del dashboard: hasta 5 reglas Activas de la cuenta elegida, cada una con lo de hoy sin resolver o lo próximo Programado y su cantidad de vencidas. Ordenadas por fecha; una regla Activa que solo tiene vencidas va sin ocurrencia y al final (corregido el 19/12/2026, ver el registro de decisiones).
- [x] Cada fila muestra el ícono, la descripción, la fecha relativa, el monto y el estado; un badge con la cantidad de vencidas si la regla tiene una o más. Sin ocurrencia, "Sin próximas fechas" y sin "Confirmar".
- [x] "Confirmar" abre el mismo diálogo de ocurrencia.
- [x] Link al detalle de la regla y "Ver todo" hacia Recurrentes.
- [x] Estados de carga, vacío y error. Se eliminan los datos de ejemplo.
- [x] Tests: consulta del dashboard (integración) y service del frontend.

Spec: `../spec.md`.
