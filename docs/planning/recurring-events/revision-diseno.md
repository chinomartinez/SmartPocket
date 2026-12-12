# Revisión del diseño de transacciones recurrentes

Registro de la revisión de `diseno-funcional.md`, `spec.md` y los tickets de `issues/`. Se hace antes de seguir con el ticket 03, porque un error en el diseño se arrastra a todos los tickets.

**Regla de la revisión:** no se modifican el diseño, la spec ni los tickets hasta cerrar todos los bloques. Las decisiones se anotan acá y al final se aplican juntas.

## Método

1. **Diseño funcional por bloques**, uno a la vez: resumen, lo que está mal o incompleto, y 2 o 3 preguntas con casos concretos.
2. **Spec**, completa, marcando lo que agrega o contradice al diseño.
3. **Tickets**: primero una vista general (corte, orden, dependencias, qué falta) y después uno por uno.
4. **Pasada final de coherencia** antes de actualizar los documentos, porque una decisión de un bloque posterior puede romper uno anterior.

## Bloques

| # | Bloque | Estado |
|---|---|---|
| 1 | Modelo: regla, ocurrencia, transacción | Cerrado |
| 2 | Patrón de recurrencia | Cerrado |
| 3 | Estados y ciclo de vida | Cerrado |
| 4a | Flujos: crear, confirmar, omitir, deshacer, autoconfirmar | Cerrado |
| 4b | Flujos: editar, cancelar, eliminar | Pendiente |
| 5 | UI | Pendiente |
| 6 | Job, zona horaria y casos borde | Pendiente |
| — | Spec | Pendiente |
| — | Tickets | Pendiente |

## Bloque 1: Modelo (cerrado)

### Principio

- **P1. Lo pasado es independiente.** Editar la regla solo afecta lo que viene. Lo confirmado u omitido y sus transacciones nunca cambian solos.

### Regla

- Es la **plantilla** (cuenta, categoría, descripción, monto) más el **patrón** (cuándo se repite).
- **H2. El tipo sale de la categoría.** No hay un campo ingreso/gasto aparte. No puede haber una regla de gasto con categoría de ingreso. Hoy el backend no valida que coincidan; solo filtra la pantalla.
- **H3. Cambio de moneda:** si se cambia a una cuenta con otra moneda, se avisa ("estás pasando de 100k pesos a 100k dólares").
- **H1. Estados de la regla:**

| Estado | Cuándo |
|---|---|
| Activa | Tiene vencimientos futuros o pendientes sin resolver. |
| Cancelada | El usuario la canceló. Es el único estado que se guarda. |
| Finalizada | Sin futuro y sin pendientes. Se deduce. Si se edita el fin y vuelve a haber futuro, queda Activa sola. |

  No existe "Inactiva": mezclaba el estado de la regla con lo que les pasa a la cuenta o la categoría.

### Ocurrencia

- **Estados:** Programada (solo proyección), Pendiente (o "Vencida"), Confirmada y Omitida. Son distintos de los estados de la regla.
- **H4. Copia de datos:** al vencer, guarda una copia de los datos de la regla. Así el historial muestra qué se esperaba, incluso en las omitidas.

### Confirmar

- **H4. El diálogo se precarga con la copia** y deja cambiar **cuenta, categoría, monto y fecha**. La plantilla es solo una propuesta.
- **Confirmación tardía:** se puede confirmar tarde aunque la regla esté cancelada o su cuenta eliminada; se elige otra cuenta en el diálogo.
- Una ocurrencia no se "edita": se resuelve (confirmar, omitir, deshacer).

### Cancelar y eliminar

- **H9. Cancelar corta todo lo posterior a hoy.** Lo que ya venció, pendiente o confirmado (incluso autoconfirmado ese mismo día), sigue y se puede resolver.
- **H10. Reemplazado en el bloque 3:** una cancelada se reactiva editándola, igual que una finalizada. No hay "Duplicar". (La propuesta original era no editar canceladas por el hueco de vencimientos pasados; con H6 ese hueco dejó de ser un problema.)
- **H7. Cuenta o categoría eliminada:** si la usa una regla activa, se avisa y la regla se cancela. Hoy eliminar es un borrado lógico sin aviso y la regla probablemente desaparezca en silencio de la lista (no verificado).

### Qué cambia respecto del diseño actual

| Tema | Hoy dice | Pasa a decir |
|---|---|---|
| Tipo ingreso/gasto | Campo propio de la regla | Sale de la categoría |
| Estado de la regla | No está definido | Activa, Cancelada o Finalizada |
| "Inactiva" (cuenta o categoría eliminada) | La regla no se proyecta (RN-28) | Se avisa y se cancela |
| Diálogo de confirmación | Monto y fecha | Monto, fecha, cuenta y categoría |
| Transacción hereda de la ocurrencia (RN-11) | Hereda la copia | Toma lo que se eligió en el diálogo, precargado con la copia |
| Cancelar | "Desde hoy" (ambiguo) | Corta lo posterior a hoy |
| Editar una cancelada | No dice | Se edita y se reactiva desde hoy (ver H10 en el bloque 3) |
| Cambio de moneda | No dice | Se muestra una advertencia |

## Bloque 2: Patrón de recurrencia (cerrado)

- **H5. "Primer vencimiento" pasa a ser "Comienza el"** (por defecto, hoy). Es solo la fecha desde la que corre la regla; no es un vencimiento ni un recordatorio, y ese día no pasa nada si no coincide con el patrón.
  - **Semanal y mensual:** el primer vencimiento se calcula como el primer día elegido a partir de "Comienza el". Ejemplo: "cada mes, días 2, 3 y 4", comienza el 09/12 → 02/01, 03/01, 04/01; comienza el 09/01 → 02/02.
  - **Diaria y anual:** "Comienza el" es el primer vencimiento.
  - **Única:** el campo se llama "Fecha".
  - Desaparecen el error "el primer vencimiento debe caer en uno de los días elegidos" y el cambio automático de días. Hay que actualizar ADR-0003 y RN-31/32.
  - Se validó contra otra app de recordatorios, que usa "fecha de inicio" con la misma lógica.
- **H11. El preview destaca el primer vencimiento calculado**, por ejemplo "Primer vencimiento: viernes 2 de enero", y abajo los siguientes.
- **H12. El "cada N" se cuenta desde el primer vencimiento.** "Cada 3 meses, día 16", comienza el 20/12 → 16/01, 16/04, 16/07.
- **H13. La fecha de fin está incluida.** "Hasta el 16/06" incluye el 16/06.
- **H14. Límites:** intervalo hasta 99 y cantidad hasta 1000. Se agregaron en el ticket 02; se mantienen y se escriben en la spec.
- **H15. Textos del formulario:** "Comienza el: [fecha]" y "Termina: Nunca / Hasta una fecha / Después de N veces". Con "Hasta una fecha" aparece "Termina el: [fecha]". Igual que "Comienza el", "Termina el" es un límite, no un vencimiento: con día 16 y termina el 10/06, el último es el 16/05.
- **H16. Un patrón sin vencimientos es un error.** Ejemplo: "cada mes, días 2, 3 y 4", comienza el 09/12, termina el 20/12. Da error ("entre esas fechas no hay vencimientos") y el preview muestra el motivo.
- **Recordatorios (fuera de alcance):** queda para la feature de recordatorios definir si se basan en "Comienza el" / "Termina el", en las fechas de cada vencimiento ("2 días antes") o en ambas.
- Si "Comienza el" puede ser una fecha pasada se decide con H6 (bloque 3).

## Bloque 3: Estados y ciclo de vida (cerrado)

- **H6. Siempre de hoy en adelante.** "Comienza el" no puede ser pasado y nunca se generan vencimientos pasados, ni al crear ni al editar o reactivar una regla. Desaparecen la "materialización del pasado al crear", el límite de 12 meses y los casos del pago único con fecha pasada y del preview que no coincidía con el guardado. Si algo de este mes ya venció, se carga como transacción normal.
- **El hueco es consecuencia de P1.** Si una regla estuvo cancelada o finalizada y se reactiva, los vencimientos del período inactivo no existen: no se activó la regla. Con fin por cantidad, esas fechas cuentan igual (extender de 12 a 18 veces tres meses tarde deja 3 vencimientos nuevos), y el preview muestra los próximos como siempre. No hace falta un aviso especial.
- **H10 (reemplaza al del bloque 1). Cancelada y Finalizada se reactivan editándolas**, desde hoy. No hay "Duplicar".
- **H17. Lo vencido no se omite solo.** Una pendiente queda como "Vencida" hasta que el usuario la confirme u omita. No hay un estado nuevo: "Vencida" es la etiqueta de una Pendiente con fecha pasada. Consecuencias:
  - Se agrega la acción **"Omitir todas las vencidas"** de una regla, para no acumularlas.
  - Los 7 días dejan de ser "gracia" y quedan solo como **ventana de autoconfirmación**: si el servidor estuvo caído más de 7 días, esas ocurrencias quedan pendientes para confirmar a mano.
  - **Deshacer** (solo aplica a una confirmación) siempre vuelve a Pendiente.
  - Desaparece el motivo de omisión "gracia vencida".
  - Las dudas sobre la autoconfirmación se tratan en el bloque 4.

## Bloque 4a: Crear, confirmar, omitir, deshacer y autoconfirmar (cerrado)

El bloque 4 se partió en 4a (crear, confirmar, omitir, deshacer, autoconfirmar) y 4b (editar, cancelar, eliminar).

Decidido:

- **H18. Regla nueva que vence hoy:** "Comienza el" incluye hoy. El vencimiento de hoy aparece en el momento como Pendiente, o Confirmada si tiene autoconfirmación.
- **H19. Autoconfirmación solo el mismo día.** Se autoconfirma si el vencimiento se procesa ese mismo día, ya sea por el job de las 00:10 o por la puesta al día cuando arranca el servidor. Si se procesa un día después o más, queda Pendiente/Vencida para confirmar a mano. Desaparecen los 7 días por completo.
  - Los vencimientos que el servidor no procesó por estar caído los crea como Pendientes la puesta al día al arrancar (ADR-0002), sin duplicar.
  - La autoconfirmación no cambia el estado de la regla.

- **H20. Confirmar u omitir por adelantado.** Se puede confirmar u omitir cualquier vencimiento visible en la lista (hasta 90 días), no solo los vencidos. Reemplaza "Confirmación manual de una ocurrencia futura: fuera del MVP" y "Omitir un vencimiento futuro: fuera del MVP".
  - La ocurrencia se guarda en ese momento, ya resuelta. Se sigue identificando por su **vencimiento** (por ejemplo 16/12); la **fecha de pago** vive en la transacción y no puede ser posterior a hoy, igual que una transacción normal.
  - El job no toca lo ya resuelto: el día del vencimiento la encuentra resuelta y no hace nada, ni la autoconfirma.
- **H21. Marca "No se pudo confirmar automáticamente"** en la Pendiente de una regla con autoconfirmación que no se procesó el mismo día.
- **H22. La descripción también se puede cambiar en el diálogo de confirmación.** El diálogo queda con monto, fecha de pago, cuenta, categoría y descripción, todos precargados con la copia de la ocurrencia: son datos de plantilla.

Para el 4b:

- Pagaste por adelantado el 16/01 y después cambiás el patrón al día 20. El patrón nuevo proyecta el 20/01: ¿enero queda con dos pagos? Idea inicial del usuario: lo pagado se mantiene (P1) y el patrón nuevo afecta a las Programadas, pero falta resolver este caso.

## Temas abiertos

| # | Tema | Dónde se trata |
|---|---|---|
| H8 | Patrón general de eliminación para todo lo que depende de cuentas y categorías (tarjetas, transacciones, etc.). | Fuera de esta feature: ADR o issue aparte |

## Observaciones de los tickets 01 y 02 (para la revisión de tickets)

- Ticket 01: el estado sigue en `ready-for-agent` aunque está completo.
- Ticket 02: los textos del fin quedaron "Nunca / En fecha / Cantidad"; se quiere "Nunca / Hasta una fecha / Después de N veces".
- Ticket 02: el preview muestra el motivo cuando el patrón no es válido. Generó dudas; revisar en el bloque 5 (UI).
- Ticket 02: los chips con "+ Agregar día" para los días del mes fueron un pedido explícito. Se mantienen.
