# 02: Patrones completos de recurrencia

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario puede crear reglas únicas, diarias, semanales con varios días, mensuales con varios días del mes y anuales, con intervalo "cada N" y fin por fecha o cantidad. El formulario muestra un preview de las próximas tres ocurrencias.

**Blocked by:** 01 — Registrar una regla mensual y ver su próximo vencimiento.

- [ ] Frecuencias única, diaria, semanal, mensual y anual, con intervalo mayor o igual a uno.
- [ ] Semanal con varios días de la semana; mensual con varios días del mes.
- [ ] Los días inexistentes se ajustan al último del mes y los que colapsan se deduplican.
- [ ] El fin es por fecha o por cantidad, excluyente, y no aplica a la frecuencia única.
- [ ] El formulario muestra un preview de las próximas tres ocurrencias.
- [ ] Se valida que el primer vencimiento caiga en un día elegido y que el fin no sea anterior al inicio.
- [ ] El calendario cubre fin de mes, año bisiesto, varios días y frecuencia única con tests unitarios.
- [ ] El schema del formulario cubre los casos inválidos con tests.
