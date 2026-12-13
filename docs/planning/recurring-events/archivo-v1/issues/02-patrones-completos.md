# 02: Patrones completos de recurrencia

Type: enhancement
Status: done

**What to build:** El usuario puede crear reglas únicas, diarias, semanales con varios días, mensuales con varios días del mes y anuales, con intervalo "cada N" y fin por fecha o cantidad. El formulario muestra un preview de las próximas tres ocurrencias.

**Blocked by:** 01 — Registrar una regla mensual y ver su próximo vencimiento.

- [x] Frecuencias única, diaria, semanal, mensual y anual, con intervalo mayor o igual a uno.
- [x] Semanal con varios días de la semana; mensual con varios días del mes.
- [x] Los días inexistentes se ajustan al último del mes y los que colapsan se deduplican.
- [x] El fin es por fecha o por cantidad, excluyente, y no aplica a la frecuencia única.
- [x] El formulario muestra un preview de las próximas tres ocurrencias.
- [x] Se valida que el primer vencimiento caiga en un día elegido y que el fin no sea anterior al inicio.
- [x] El calendario cubre fin de mes, año bisiesto, varios días y frecuencia única con tests unitarios.
- [x] El schema del formulario cubre los casos inválidos con tests.

## Notas de implementación

Decisiones tomadas durante la implementación y la revisión, ya reflejadas en `diseno-funcional.md`:

- Los días del mes se eligen con chips y un selector "+ Agregar día" en lugar de la grilla del 1 al 31, para que el formulario sea más compacto.
- Si el patrón no es válido, el preview muestra el motivo (por ejemplo, que el primer vencimiento no cae en un día elegido) en lugar de un mensaje genérico.
- La frecuencia única ignora el intervalo: no hace falta una frecuencia "Ninguna".
- "Hoy" se calcula en la zona horaria del usuario con `UserClock` (ADR-0002); el ticket 03 puede reutilizarlo.
