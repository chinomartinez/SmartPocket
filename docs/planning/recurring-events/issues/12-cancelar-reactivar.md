# 12: Cancelar y volver a activar

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario cancela una regla: deja de generar fechas posteriores a hoy y conserva lo guardado, incluido lo resuelto por adelantado. Una regla Cancelada o Finalizada vuelve a estar Activa editándola; las fechas del período en que no estuvo activa no aparecen (H9, H10, C10).

**Blocked by:** 11 — Editar la regla.

- [x] Acción "Cancelar" en Reglas y en el detalle, con confirmación previa. Procesa hoy y fija la fecha de cancelación en hoy.
- [x] Lo vencido de una regla cancelada se sigue mostrando en Vencidas y se puede resolver. Lo resuelto por adelantado se conserva.
- [x] El job no genera fechas posteriores a la fecha de cancelación.
- [x] Editar una regla Cancelada le quita la cancelación y fija en hoy la fecha desde la que genera: el hueco no se genera, pero cuenta para "después de N veces".
- [x] La pestaña Reglas muestra el estado Cancelada y el filtro lo incluye. Una Cancelada no tiene próxima ocurrencia, salvo la Pendiente de hoy si se canceló el día de un vencimiento: muestra "Sin próximas fechas" y sus vencidas (corregido el 19/12/2026).
- [x] Tests de integración: cancelar con Vencidas y con pagos por adelantado, job después de cancelar, volver a activar con el inicio conservado y con el inicio movido.

Spec: `../spec.md`.
