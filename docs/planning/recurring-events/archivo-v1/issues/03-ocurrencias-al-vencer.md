# 03: Materializar ocurrencias al vencer y mostrar estados

Type: enhancement
Status: ready-for-agent

**What to build:** Cuando llega la fecha de vencimiento, la ocurrencia se registra como Pendiente; si pasan siete días sin confirmarla, pasa a Omitida. La página de Próximos muestra Programada, Pendiente, Vencida y Omitida, con filtros, y el sistema se pone al día aunque el backend haya estado apagado.

**Blocked by:** 02 — Patrones completos de recurrencia.

- [ ] Al vencer, la ocurrencia se persiste como Pendiente.
- [ ] A los siete días sin confirmar, pasa a Omitida con motivo de gracia vencida.
- [ ] El job diario y el catch-up al arrancar procesan las fechas perdidas sin duplicar ocurrencias.
- [ ] La lista muestra Programada, Pendiente, Vencida y Omitida, ordenada por fecha.
- [ ] La lista permite filtrar por tipo, cuenta, categoría, estado y texto.
- [ ] Una regla con primer vencimiento pasado materializa el pasado al crearse.
- [ ] El cálculo de "hoy" usa la zona horaria configurada, no UTC.
- [ ] El evaluador está cubierto por tests de integración y las etiquetas de estado por tests unitarios.
