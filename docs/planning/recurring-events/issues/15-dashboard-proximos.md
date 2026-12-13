# 15: Dashboard con datos reales

Type: enhancement
Status: ready-for-agent

**What to build:** El widget de próximos del dashboard deja los datos de ejemplo y muestra hasta 5 reglas con su próxima ocurrencia, la cantidad de vencidas, confirmar rápido y links al detalle de la regla y a la página completa.

**Blocked by:** 04 — Confirmar una ocurrencia; 10 — Detalle de la regla.

- [ ] Consulta del dashboard: hasta 5 reglas, cada una con su próxima ocurrencia (la Programada o Pendiente más antigua) y su cantidad de vencidas, ordenadas por fecha.
- [ ] Cada fila muestra el ícono, la descripción, la fecha relativa, el monto y el estado; un badge con la cantidad de vencidas si la regla tiene más de una.
- [ ] "Confirmar" abre el mismo diálogo de ocurrencia.
- [ ] Link al detalle de la regla y "Ver todo" hacia Recurrentes.
- [ ] Estados de carga, vacío y error. Se eliminan los datos de ejemplo.
- [ ] Tests: consulta del dashboard (integración) y service del frontend.

Spec: `../spec.md`.
