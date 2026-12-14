# 03: Ocurrencias al vencer

Type: enhancement
Status: ready-for-agent

**What to build:** Cuando llega la fecha de un vencimiento, se guarda como **Pendiente**, aunque el usuario no abra la app. Lo hace el job de las 00:10, la puesta al día al arrancar el servidor o, si la regla vence hoy, la creación de la regla. Las Pendientes con fecha pasada se muestran como **Vencidas**, arriba de Próximos, cualquiera sea el período (ADR-0004, ADR-0005).

**Blocked by:** 02 — Próximos: Programadas por período.

- [x] Entidad ocurrencia, identificada por regla + vencimiento, con índice único. Guarda el estado y la copia de la plantilla (cuenta, categoría, descripción y monto planificado), que no cambia nunca (H4, H24).
- [x] La regla guarda la fecha desde la que genera ocurrencias: hoy al crearla. Las fechas anteriores nunca se generan (H6).
- [x] Servicio compartido de procesar vencimientos: para cada fecha del calendario desde la fecha desde la que genera hasta hoy, sin ocurrencia guardada, la crea como Pendiente con la copia. Nunca modifica una ocurrencia existente; es idempotente.
- [x] Job en segundo plano a las 00:10 de la zona horaria configurada, y puesta al día al arrancar. Si el servidor estuvo caído, crea las que faltan sin duplicar. "Hoy" sale del reloj del usuario.
- [x] Crear una regla que vence hoy guarda ese vencimiento en el momento (H18).
- [x] Los GET no escriben.
- [x] Próximos muestra arriba todas las Vencidas (etiqueta roja) y en el período las Pendientes de hoy (ámbar) junto a las Programadas.
- [x] Tests de integración con hoy fijo: guardar al vencer, puesta al día de varios días sin duplicar, no tocar lo existente, regla que vence hoy y las Vencidas en la consulta de Próximos.

Spec: `../spec.md`.
