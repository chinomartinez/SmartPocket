# 11: Editar la regla

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario edita la plantilla, el patrón, "Comienza el", el fin y la confirmación automática de una regla. Lo ya guardado no cambia: editar solo afecta a las Programadas (P1, H23, H24, C8).

**Blocked by:** 03 — Ocurrencias al vencer; 09 — Pestaña Reglas.

- [x] El diálogo de regla en modo editar, accesible desde Reglas y desde el detalle.
- [x] "Comienza el" viene con la fecha actual de la regla: si no se toca, se conserva aunque sea pasada; si se cambia, solo puede ser hoy o una fecha posterior (C8).
- [x] "Termina el" puede quedar como estaba aunque sea pasado; si se cambia, debe ser igual o posterior a hoy. Nunca anterior a "Comienza el" (decisión del usuario, 17/12/2026). Un fin que deja todo en el pasado no es error: la regla queda Finalizada (H28).
- [x] Pasos al guardar: procesar hoy con los datos viejos, aplicar el cambio, fijar en hoy la fecha desde la que genera y procesar hoy con los datos nuevos (C12).
- [x] Las ocurrencias guardadas no cambian, ni siquiera las Pendientes. Una fecha guardada que cae en el patrón nuevo queda como está y cuenta para el fin (C9).
- [x] Con "Después de N veces", las guardadas desde "Comienza el" cuentan para las N, aunque el patrón nuevo no caiga en su fecha; las anteriores a "Comienza el" no cuentan. Ejemplo: día 10, 12 veces desde el 09/01, hoy 16/03 con 3 guardadas; se cambia al día 15 sin tocar "Comienza el" → 3 guardadas + 9 Programadas (15/04 a 15/12), no 13. (Corregido el 17/12/2026: decía "hoy 13/03", y ese día la próxima es el 15/03 y la última el 15/11.) Hoy `RecurrenceTimeline` suma las guardadas fuera del calendario sin descontar lugares: buscar una forma eficiente de contarlas (observaciones-pendientes.md, punto 6).
- [x] La revisión de confirmar u omitir por adelantado (`RecurringTransaction.IsScheduled`) tiene en cuenta las ocurrencias guardadas, para no aceptar una fecha que quedó más allá del fin.
- [x] La vista previa del diálogo en modo editar muestra dónde termina la regla con los datos nuevos (la última fecha o cuántas quedan).
- [x] Al editar se puede elegir una categoría de cualquier tipo (el selector solo filtra). Aviso de cambio de moneda.
- [x] Prender o apagar la confirmación automática afecta solo a lo que todavía no llegó.
- [x] Tests de integración: cambiar solo datos, cambiar el patrón con una Vencida del patrón viejo, conservar o mover "Comienza el", extender cuotas, fecha guardada que cuenta (también fuera del calendario nuevo), confirmar por adelantado más allá del fin y vencimiento de hoy después de editar.

Spec: `../spec.md`.
