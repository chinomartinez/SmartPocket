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
| 4b | Flujos: editar, cancelar, eliminar | Cerrado |
| 5a | UI: página, detalle de la regla y diálogos | Cerrado |
| 5b | UI: formulario de la regla y preview | Cerrado |
| 6 | Job, zona horaria y casos borde | Cerrado |
| — | Pasada de coherencia | Cerrada |
| — | Spec | Pendiente |
| — | Tickets | Pendiente |

## Bloque 1: Modelo (cerrado)

### Principio

- **P1. Lo que ya sucedió no cambia al editar la regla.** (Redacción ajustada en el bloque 4b.)
  - Ya sucedió todo lo guardado: pendientes, vencidas, confirmadas, omitidas y sus transacciones.
  - Editar la regla solo cambia lo que todavía no sucedió: las fechas futuras que se muestran como Programadas.
  - Lo que ya sucedió solo cambia si el usuario actúa sobre esa ocurrencia: confirmar, omitir, deshacer o editar su transacción.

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
- Una ocurrencia no se "edita": se resuelve (confirmar, omitir, deshacer). **Ampliado en H25 (bloque 4b):** la transacción de una ocurrencia confirmada sí se edita desde la ocurrencia.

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

- Pagaste por adelantado el 16/01 y después cambiás el patrón al día 20. El patrón nuevo proyecta el 20/01: ¿enero queda con dos pagos? Idea inicial del usuario: lo pagado se mantiene (P1) y el patrón nuevo afecta a las Programadas, pero falta resolver este caso. **Resuelto en H23.**

## Bloque 4b: Editar, cancelar y eliminar (cerrado)

- **H23. Cambio de patrón sin "período".** Al editar el patrón se elige "Comienza el" (por defecto, hoy) y el preview muestra lo que viene. Las ocurrencias ya guardadas (Pendientes, Vencidas o resueltas) quedan como están y el usuario decide qué hacer con cada una. Ejemplo: el alquiler pasa del día 10 al 15 con el 10/12 vencido. El 10/12 sigue vencido y aparece el 15/12; si no se quieren dos pagos en diciembre, se omite uno o se pone "Comienza el 01/01". También resuelve el caso del 16/01 pagado por adelantado con cambio al día 20. Desaparecen el concepto de "período" y el motivo de omisión "Reemplazada" (`Superseded`), y RN-24 se reemplaza.
- **H24. Una ocurrencia guardada no cambia al editar la regla**, ni siquiera si está Pendiente (aplica P1). Su copia de datos queda fija desde que se guardó. Editar la regla solo afecta a las Programadas. Si la regla sube de precio y hay una Vencida, el diálogo de confirmar trae el monto viejo y se corrige ahí (H22). Reemplaza "las Pendientes se actualizan con la plantilla nueva".
- **H25. Qué se edita en una ocurrencia.** Reemplaza "una ocurrencia no se edita, se resuelve" (bloque 1).

| Dato | ¿Editable? | Por qué |
|---|---|---|
| Fecha de vencimiento | No | Es su identidad (H20). |
| Copia de la plantilla | No | Es lo que estaba previsto. Solo precarga el diálogo de confirmar (H4). |
| Estado | No se edita | Cambia con acciones: confirmar, omitir, deshacer. |
| Marcas del sistema ("No se pudo confirmar automáticamente", motivo de omisión) | No | Las pone el sistema. |
| Transacción (solo si está Confirmada) | Sí | Monto, fecha de pago (no futura), cuenta (con aviso de moneda, H3), categoría y descripción. Son los mismos datos que el diálogo de confirmar (H22). |

  - Una Pendiente o una Omitida no tienen transacción, así que no tienen nada para editar: se confirman, se omiten o se deshacen.
  - **La transacción de una ocurrencia se edita solo desde la ocurrencia**, nunca desde Transacciones, para que no se desincronicen (se mantiene RN-12, ampliado: antes solo permitía deshacer).
- **H26. La categoría se cambia solo por una del mismo tipo**, tanto al confirmar como al editar la transacción. Como el tipo sale de la categoría (H2), cambiarla a una de otro tipo convertiría un gasto en ingreso.
- **H27. Eliminar una regla con historia muestra una advertencia:**
  > "Esta regla tiene N pagos registrados. Si solo querés que no vengan más, cancelala."
  > - **Conservar las transacciones:** pasan a ser transacciones normales y se editan desde Transacciones.
  > - **Eliminar también las transacciones:** los saldos de las cuentas cambian.
  > - Cancelar la regla en lugar de eliminarla.

  Con la regla eliminada ya no hay una ocurrencia con la que desincronizarse, así que no se contradice H25. Las Pendientes y Vencidas se eliminan con la regla. Antes, las transacciones quedaban bloqueadas porque no se editaban desde Transacciones y su ocurrencia ya no se veía.
- **H28. El fin puede quedar antes de algo ya resuelto.** Ejemplo: el 05/12 se paga por adelantado el alquiler del 10/01 y después la regla pasa a terminar el 31/12. El pago queda como historia (P1) y después del fin no hay más ocurrencias. Se elimina RN-23 ("el fin no puede excluir una ocurrencia ya materializada").

### Qué cambia respecto del diseño actual

| Tema | Hoy dice | Pasa a decir |
|---|---|---|
| Cambio de patrón (RN-24) | Reemplaza la Pendiente del período (`Superseded`) | Se elige "Comienza el"; lo guardado queda y lo resuelve el usuario |
| Pendientes al editar la regla | Se actualizan con la plantilla nueva | No cambian; solo cambian las Programadas |
| Editar la transacción recurrente (RN-12) | Solo se deshace desde la ocurrencia | Se edita y se deshace desde la ocurrencia |
| Categoría al confirmar o editar | No dice | Solo del mismo tipo |
| Eliminar una regla | Borra la regla; las transacciones quedan bloqueadas | Advertencia: conservar (pasan a normales) o eliminar las transacciones, o cancelar |
| Fin antes de algo resuelto (RN-23) | Prohibido | Permitido; lo resuelto se conserva |

## Bloque 5a: Página, detalle de la regla y diálogos (cerrado)

El bloque 5 se partió en 5a (página, detalle y diálogos) y 5b (formulario de la regla y preview).

- **H29. Estructura.** La sección del menú pasa de "Próximos" a **"Recurrentes"**, con dos pestañas:

| Pestaña | Qué muestra | Acciones |
|---|---|---|
| Próximos | Arriba, las **Vencidas**, siempre visibles cualquiera sea el período (no son historia, son tareas pendientes). Debajo, **lo que viene** en el período elegido, contado desde hoy. Lo resuelto por adelantado queda en su fecha con su badge. | Confirmar, omitir, deshacer y editar la ocurrencia; ir a la regla |
| Reglas | Grilla con todas las reglas y su estado (Activa, Cancelada, Finalizada). En mobile, tarjetas. | Crear, editar (también reactiva), cancelar, eliminar, ver detalle |

  - **Filtros de Próximos:** período (Hoy / Semana / Mes / Año / Personalizado, por defecto Mes, siempre desde hoy), tipo, cuenta, categoría y búsqueda.
  - **Filtros de Reglas:** estado, tipo, cuenta, categoría y búsqueda.
  - Desaparece el filtro "incluir canceladas", porque lo cubre el filtro de estado de Reglas.
  - Desaparece el límite de 90 días: lo que se ve lo decide el período. Con H20, todo lo que se ve se puede confirmar u omitir por adelantado.
  - **Próximos mira hacia adelante; el historial mira hacia atrás y vive en cada regla.**
- **H30. El detalle de la regla tiene página propia** (por ejemplo "Recurrentes › Netflix"), con link desde Próximos y desde el dashboard. Muestra:
  - los datos de la regla y el sello "Autoconfirmación";
  - sus Vencidas, con "Omitir todas las vencidas";
  - sus próximas fechas;
  - el **historial**, con el mismo filtro de período que Transacciones;
  - las acciones Editar, Cancelar y Eliminar (con la advertencia de H27).

  No hay un historial general de todas las reglas: los pagos ya están en Transacciones.
- **H31. Dos diálogos, cada uno para crear y editar:**
  - **Regla:** crear y editar.
  - **Ocurrencia:** confirmar y editar. Tienen los mismos campos (monto, fecha de pago, cuenta, categoría del mismo tipo y descripción), con el aviso de moneda (H3). Solo cambia el botón: "Registrar pago" o "Registrar cobro" al confirmar, "Guardar cambios" al editar.
- **Acciones según el estado de la ocurrencia:**
  - Programada: confirmar u omitir.
  - Pendiente o Vencida: confirmar u omitir.
  - Confirmada: editar o deshacer.
  - Omitida: deshacer.
- **Widget del dashboard:** queda como está, con un link al detalle de la regla.

### Qué cambia respecto del diseño actual

| Tema | Hoy dice | Pasa a decir |
|---|---|---|
| Layout (7.1) | Maestro-detalle: lista y panel de la regla | Pestañas Próximos y Reglas, más una página de detalle |
| Menú | "Próximos" | "Recurrentes" |
| Lista (5.2) | Pendientes y Programadas hasta hoy + 90 días | Vencidas siempre visibles, más lo que viene en el período elegido |
| Filtros (5.2) | Búsqueda, tipo, estado, cuenta, categoría, "incluir canceladas" | Próximos: período, tipo, cuenta, categoría, búsqueda. Reglas: estado, tipo, cuenta, categoría, búsqueda |
| Historial | En el detalle, sin filtro | En el detalle, con el filtro de período de Transacciones |
| Acciones por fila (5.2) | Confirmar (pendiente u omitida), Omitir, Ver regla | Según el estado, como se describe arriba |
| Diálogo de confirmación (7.3) | Monto y fecha; el resto es solo un resumen | Edita todo; el mismo diálogo sirve para editar la transacción |
| Cuenta o categoría eliminada (5.3) | Aviso y la regla no se proyecta | Lo reemplaza H7 |

## Bloque 5b: Formulario de la regla y preview (cerrado)

- **H32. El selector Ingreso/Gasto se mantiene como filtro de categorías.** No se guarda, porque el tipo sale de la categoría (H2). Si se cambia, se borra la categoría elegida.
- **H33. "Comienza el" al editar.**
  - Si cambian solo los datos (monto, cuenta, categoría, descripción), no se pide fecha y el cambio aplica a las Programadas.
  - Si cambia el patrón o se reactiva la regla, aparece "Comienza el", con hoy por defecto, como en una regla nueva.
  - La fecha de inicio original se ve en el detalle, como dato.
- **H34. Los errores del patrón se muestran solo debajo del campo que está mal**, en rojo, como en el resto de los formularios. El preview no muestra errores: dice "Completá el patrón para ver las fechas", en gris. Ajusta H16: "entre esas fechas no hay vencimientos" se muestra debajo de "Termina el".
- **Leyenda de la autoconfirmación:** "Se confirma sola el día del vencimiento. Si ese día no se pudo, queda pendiente para que la confirmes vos" (H19 y H21).
- Se eliminan el error "el primer vencimiento debe caer en uno de los días elegidos" (H5) y el aviso de "vencimientos pasados que se materializarán" (H6).

### Qué cambia respecto del diseño actual (7.2)

| Tema | Hoy dice | Pasa a decir |
|---|---|---|
| Tipo segmentado | Campo de la regla | Solo filtra categorías |
| Días preseleccionados | El del primer vencimiento | Nada automático |
| Primer vencimiento | Campo propio | "Comienza el" ("Fecha" en la única); al editar, solo si cambia el patrón o se reactiva |
| Preview | Próximas 3 y aviso de vencimientos pasados | Destaca el primer vencimiento; sin aviso de pasados; sin errores |
| Error del patrón | En línea y también en el preview | Solo debajo del campo |
| Autoconfirmación | "Se confirmará automáticamente el día del vencimiento" | Agrega qué pasa si ese día no se pudo |

## Bloque 6: Job, zona horaria y casos borde (cerrado)

Cómo queda el job con lo ya decidido:

- Corre a las 00:10 y al arrancar el servidor (puesta al día).
- Guarda los vencimientos del día como Pendientes, o como Confirmadas si la regla tiene autoconfirmación (H19).
- Si el servidor estuvo caído, crea como Pendientes las que faltan, sin duplicar.
- No toca lo resuelto por adelantado (H20).
- Antes de editar una regla, se guardan los vencimientos ya llegados que todavía no estaban guardados, para que conserven los datos viejos (H24).

Decidido:

- **H35. "Después de N veces" cuenta vencimientos**, pagados u omitidos. Doce cuotas son doce vencimientos: si se omite una, la regla no se estira un mes. Coincide con H6, donde las fechas del hueco también cuentan.
- **H36. Deshacer.** Una Confirmada (a mano, autoconfirmada o confirmada por adelantado) o una Omitida vuelve a:
  - **Pendiente**, si su fecha ya llegó;
  - **Programada**, si su fecha todavía no llegó, como si nunca se hubiera tocado. Cuando llega el día, el job la crea normalmente y la autoconfirma si corresponde.

  **El job nunca toca una ocurrencia que ya existe.** Solo autoconfirma al crearla por primera vez, así que después de deshacer no la vuelve a confirmar, ni ese día ni después. Ajusta H17 ("deshacer siempre vuelve a Pendiente").
- **H37. La zona horaria queda fija en la configuración.** Cambiarla o contemplar viajes queda fuera del MVP.
- **Vencimiento de hoy entre las 00:00 y las 00:10:** se ve como Programada hasta que corre el job. Con H20 igual se puede confirmar; no hace falta nada más.
- **La tabla de casos borde del diseño (sección 10) se reescribe completa en la pasada final.** Casi toda quedó vieja: primer vencimiento pasado, gracia, `Superseded`, omitir una futura fuera del MVP, la Pendiente que se actualiza al editar el monto, cuenta o categoría eliminada.

## Pasada de coherencia (cerrada)

Revisión de todas las decisiones juntas, antes de regenerar la spec y los tickets. Busca decisiones que se contradicen y temas que quedaron sin decidir. **Donde esta sección choca con un bloque anterior, manda esta sección.**

### Contradicciones resueltas

- **C1. Los 7 días desaparecen del todo (H17 contra H19 y H36).** Valen H19 y H36. No quedan 7 días de gracia, ni como plazo de la autoconfirmación ni como configuración. De H17 quedan solo: lo vencido no se omite solo, "Omitir todas las vencidas" y la eliminación del motivo "gracia vencida".
- **C2. Deshacer (H17 contra H36).** Vale H36: se deshace una Confirmada o una Omitida. Vuelve a Pendiente si su fecha ya llegó, o a Programada si todavía no llegó.
- **C3. Error de un patrón sin fechas (H16 contra H34).** Vale H34. El error va en rojo debajo de "Termina el"; el preview dice "Completá el patrón para ver las fechas". De H16 queda solo que un patrón sin fechas no deja guardar.
- **C4. Editar una regla cancelada (H10 del bloque 1 contra H10 del bloque 3).** Vale el del bloque 3: se edita y vuelve a estar Activa. No existe "Duplicar".

### Decisiones nuevas

- **C5. Atajos entre Confirmada y Omitida.** Además de deshacer, se puede pasar directo de un estado resuelto al otro. Ajusta las acciones del bloque 5a:

| Estado | Acciones |
|---|---|
| Programada | Confirmar, omitir |
| Pendiente o Vencida | Confirmar, omitir |
| Confirmada | Editar, omitir (borra la transacción y pide confirmación), deshacer |
| Omitida | Confirmar (abre el diálogo de pago), deshacer |

- **C6. Se elimina el motivo de omisión.** Solo quedaba "manual", porque toda omisión la hace el usuario. No se guarda ni se muestra. La única marca del sistema que queda en una resuelta es "Confirmada por" (manual o automática). Ajusta H25.
- **C7. Finalizada = nada por resolver.** Una regla está Activa si le queda alguna Programada o Pendiente; si no, está Finalizada, aunque tenga pagos con fecha futura. Si se deshace uno de esos pagos, vuelve a ser Programada y la regla vuelve sola a Activa. Ajusta H1.
- **C8. "Comienza el" y "Termina el" al editar.** Ajusta H33 y aclara H6:
  - "Comienza el" está siempre en el formulario, en todas las frecuencias ("Fecha" en la única). Al editar, viene con la fecha actual de la regla, aunque sea pasada.
  - Si no se toca, el patrón sigue contando desde esa fecha. Si se cambia, solo se puede elegir hoy o una fecha posterior; la fecha anterior se reemplaza y el historial muestra lo que pasó antes.
  - Nunca se generan fechas pasadas (H6). Las que caen entre "Comienza el" y hoy no aparecen, pero cuentan para "después de N veces".
  - "Termina el" ("Hasta una fecha"): cualquier fecha desde hoy y no antes de "Comienza el". "Después de N veces" se cuenta desde "Comienza el". **Corregido en el ticket 11:** igual que "Comienza el", puede quedar como estaba aunque sea pasada; solo si se cambia tiene que ser hoy o posterior.
  - No hace falta distinguir entre cambiar el patrón, cambiar el fin, cambiar solo los datos o volver a activar la regla: es la misma regla para todos los casos.
  - Ejemplos: con cuotas del auto (5 de 12 pagadas), se deja el inicio y se pone 18; el seguro anual del 16/11 se extiende sin moverse de fecha; Netflix cancelado en marzo vuelve en diciembre y el hueco se ve en el historial.
- **C9. Una fecha ya guardada cuenta.** Si el patrón nuevo cae en una fecha que ya tiene ocurrencia guardada, esa ocurrencia queda como está y cuenta para "después de N veces". Ejemplo: el 05/06 ya pagado, "Comienza el 05/06", 13 veces → el 05/06 + 12 Programadas. Se deduce de H35 y H36.
- **C10. Lo resuelto por adelantado que queda fuera de la regla.**
  - Cancelar no toca lo resuelto, igual que cambiar el fin (H28), por P1. "Corta todo lo posterior a hoy" (H9) se refiere solo a las Programadas.
  - Si se deshace algo resuelto que la regla ya no genera (por cancelar, cambiar el fin o cambiar el patrón), desaparece; si era un pago, se borra la transacción. Antes se avisa: "Esta fecha ya no está en la regla; al deshacer, desaparece."
- **C11. En el detalle de la regla, lo resuelto por adelantado va en próximas fechas**, en su lugar y con su etiqueta, igual que en Próximos (H29). El historial muestra solo lo que tiene fecha anterior a hoy.
- **C12. Editar se comporta igual que crear cuando hoy es vencimiento** (extiende H18). Si hoy es vencimiento y no está guardado, se guarda en el momento, como Pendiente o como Confirmada si tiene autoconfirmación.
- **C13. La marca "No se pudo confirmar automáticamente" (H21)** se pone solo cuando el sistema crea la ocurrencia como Pendiente porque la procesó tarde. Deshacer no la agrega ni la quita.
- **C14. Categoría eliminada, igual que la cuenta.** Al confirmar o editar una ocurrencia cuya categoría se eliminó, el campo aparece vacío, con el aviso "La categoría original fue eliminada", y hay que elegir otra del mismo tipo (H26). Al editar la regla para que vuelva a estar Activa, no se guarda hasta elegir una cuenta y una categoría que existan.

## Temas abiertos

| # | Tema | Dónde se trata |
|---|---|---|
| H8 | Patrón general de eliminación para todo lo que depende de cuentas y categorías (tarjetas, transacciones, etc.). | Fuera de esta feature: ADR o issue aparte |
| H37 | Zona horaria configurable o viajes. | Fuera del MVP |
| — | Recordatorios: si se basan en "Comienza el" / "Termina el", en los vencimientos o en ambos (bloque 2). | Feature de recordatorios |

## Observaciones de los tickets 01 y 02 (para la revisión de tickets)

- Ticket 01: el estado sigue en `ready-for-agent` aunque está completo.
- Ticket 02: los textos del fin quedaron "Nunca / En fecha / Cantidad"; se quiere "Nunca / Hasta una fecha / Después de N veces".
- Ticket 02: el preview muestra el motivo cuando el patrón no es válido. Generó dudas; revisar en el bloque 5 (UI).
- Ticket 02: los chips con "+ Agregar día" para los días del mes fueron un pedido explícito. Se mantienen.

## Decisiones tomadas al implementar

- Ticket 02 (13/12/2026): el filtro de período de Próximos es propio y reemplaza "Hoy / Semana / Mes / Año / Personalizado, por defecto Mes" de H29. Opciones: Hoy, Próximos 7, 30, 90, 180 y 365 días, y Personalizado. Por defecto, Próximos 7 días. Los días se cuentan incluyendo hoy. Personalizado elige solo la fecha "hasta", sin límite por ahora (se limita si hace falta).
- Ticket 03 (13/12/2026): las reglas que ya existían generan ocurrencias desde el día en que se crearon (la fecha de creación pasa a ser su "fecha desde la que genera").
- Ticket 03 (13/12/2026): en Próximos, una ocurrencia guardada se muestra y se filtra (tipo, cuenta, categoría y texto) con su copia de la plantilla; una Programada, con los datos actuales de la regla.
- Ticket 04 (14/12/2026): en Próximos, una Confirmada se muestra y se filtra con lo que realmente se pagó (monto, cuenta, moneda, categoría y descripción de su transacción), no con la copia. Si se pagó desde otra cuenta, la fila muestra esa cuenta y su moneda.
- Ticket 04 (14/12/2026): en el diálogo de confirmar, la descripción es obligatoria (hasta 300 caracteres, como en la regla). Viene precargada con la de la copia.
- Ticket 05 (15/12/2026): la confirmación previa a omitir una Confirmada dice "¿Omitir el vencimiento del 16/10? Se eliminará el pago registrado y el saldo de la cuenta vuelve a como estaba." (en un ingreso, "el cobro registrado").
- Ticket 05 (15/12/2026): al omitir una Confirmada, la ocurrencia deja de apuntar a la transacción borrada y pierde "Confirmada por". Si después se confirma, apunta a la transacción nueva. Decisión del agente; el usuario la validó el 15/12/2026.
- Ticket 06 (15/12/2026): la confirmación previa a deshacer dice "¿Deshacer el vencimiento del 16/10?" y, en el texto, si se borra el pago ("Se eliminará el pago registrado y el saldo de la cuenta vuelve a como estaba.", o "el cobro" en un ingreso) y en qué queda: "Vuelve a quedar pendiente.", "Vuelve a quedar programada." o "Esta fecha ya no está en la regla; al deshacer, desaparece." (C10). Botón "Deshacer". Decisión del usuario.
- Ticket 07 (16/12/2026): confirmar u omitir a mano una ocurrencia con la marca "No se pudo confirmar automáticamente" quita la marca, porque ya la resolvió el usuario. Si después se deshace, vuelve a Pendiente (o Vencida) sin la marca: deshacer no la vuelve a poner (C13). En Próximos, el sello "No se pudo confirmar automáticamente" se ve solo en una Pendiente o Vencida. Decisión del usuario.
- Ticket 07 (16/12/2026): en el formulario de la regla, la confirmación automática es una casilla (el mismo componente que "Incluir en balance global" de las cuentas), apagada por defecto, con la leyenda debajo. Decisión del agente.
- Ticket 08 (16/12/2026): editar la transacción de una Confirmada la deja como confirmada a mano ("Confirmada por" manual), aunque se haya confirmado sola: el usuario ya la revisó, y deja de mostrar el sello "Confirmada automáticamente". Decisión del usuario.
- Ticket 08 (16/12/2026): al editar, el aviso de cambio de moneda compara con la moneda de la cuenta del pago, no con la de la copia: avisa solo si se cambia a una cuenta con otra moneda que la del pago. Al confirmar compara con la de la copia, y ese aviso ya se vio. Decisión del usuario.
- Ticket 08 (16/12/2026): Próximos devuelve la fecha de pago de una Confirmada para precargar el diálogo de editar. Decisión del agente.
- Ticket 09 (16/12/2026): el link para ver el detalle desde la pestaña Reglas queda para el ticket 10, que crea la página de detalle. El ticket 09 solo tiene la acción crear. Decisión del usuario.
- Ticket 09 (16/12/2026): la columna "Próxima" del listado de reglas muestra la próxima ocurrencia del glosario (la Programada o Pendiente más antigua), así que puede ser una Vencida: se ve en rojo, con la cantidad de vencidas debajo. Una regla Finalizada muestra "Sin próximas fechas" y va al final. Decisión del agente.
- Ticket 09 (16/12/2026): los filtros de la pestaña Reglas se aplican en la pantalla, porque el listado trae todas las reglas. Por defecto se ven todos los estados. La búsqueda no distingue mayúsculas, igual que en Próximos. Decisión del agente.
- Ticket 10 (17/12/2026): en el detalle de la regla, las Vencidas, las próximas fechas y el historial tienen las mismas acciones que Próximos según el estado. Si el historial no las tuviera, un pago de una fecha pasada no se podría corregir, porque no está en Próximos y no se edita desde Transacciones. Decisión del usuario.
- Ticket 10 (17/12/2026): el filtro de período del historial es el de Transacciones (Semana, Mes y Año calculados igual, y Personalizado con desde y hasta), sin "Hoy", porque lo de hoy va en las próximas fechas (C11) y "Hoy" siempre saldría vacío. Por defecto, Mes. Decisión del usuario.
- Ticket 10 (17/12/2026): la confirmación previa a "Omitir todas las vencidas" dice "¿Omitir las 3 vencidas?" y "Los vencimientos del 05/10, 05/11 y 05/12 quedan omitidos. No se creará ninguna transacción.". Con una sola: "¿Omitir la vencida?" y "El vencimiento del 05/12 queda omitido. …". Con más de 5, solo la cantidad: "Los 12 vencimientos quedan omitidos. …". Botón "Omitir todas". Decisión del usuario.
- Ticket 10 (17/12/2026): el historial se filtra por la fecha del vencimiento y se ordena del más nuevo al más viejo. El filtro no se guarda entre visitas. La confirmada a mano no lleva sello; la automática lleva "Confirmada automáticamente", igual que en Próximos. Las fechas de los textos de confirmación van siempre con dos dígitos ("05/12"), también al omitir y deshacer una sola. En "Personalizado", si el rango tiene las fechas al revés se da vuelta, y si alguna es inválida se usa el mes actual (Transacciones lo manda tal cual). El menú marca Recurrentes también en el detalle. Decisión del agente.
- Ticket 11 (17/12/2026): con "Después de N veces", PR = N − S: las Programadas son las próximas fechas del calendario desde hoy sin ocurrencia guardada, como mucho N − S (S = guardadas desde "Comienza el", de cualquier estado y caigan o no en el calendario), y nunca después de la fecha N del calendario. Ejemplos: día 10, 12 veces desde el 09/01, 3 guardadas, se cambia al día 15 el 16/03 → 15/04 a 15/12 (el 13/03 daría 15/03 a 15/11); con 6 guardadas (10/01-10/03 y 15/03-15/05) y de vuelta a 12 veces → 15/06 a 15/11, sin hueco; una regla que no generó de abril a junio sigue su curso (C8, H35) y no se estira. Reemplaza la primera versión del ticket ("las guardadas fuera del calendario ocupan los primeros lugares libres"), que dejaba huecos. Decisión del usuario.
- Ticket 11 (17/12/2026): al editar, "Termina el" puede quedar como estaba aunque sea pasado, igual que "Comienza el": se edita la regla, pero el fin no cambia. Así una regla Finalizada se puede editar (por ejemplo, cambiarle la descripción) sin mover el fin. Si se cambia, tiene que ser hoy o una fecha posterior. Corrige C8 en esa parte. Decisión del usuario.
- Ticket 11 (17/12/2026): en el preview al editar, "Termina el ..." es el último vencimiento del patrón dentro del fin. Una guardada fuera del patrón (por ejemplo, pagada por adelantado después del fin nuevo) queda guardada (H28) pero no es donde termina la regla. Ejemplo: día 10 desde el 10/06, el 10/01 pagado por adelantado el 05/12 y "Termina el 31/12" → "Termina el 10/12 · queda 1 vencimiento". Decisión del usuario.
- Ticket 11 (17/12/2026): al editar, el preview recibe la regla y muestra el próximo vencimiento y "Termina el 15/08/2027 · quedan 8 vencimientos", o "No quedan vencimientos por venir" (no dice "Finalizada", porque puede quedar alguna Vencida). Al crear no cambia. Editar invalida siempre saldos, Transacciones y el dashboard, porque puede guardar el vencimiento de hoy con confirmación automática. "Editar" está en la pestaña Reglas (un botón por regla) y en el encabezado del detalle. Decisión del agente.
- Ticket 12 (17/12/2026): solo se cancela una regla Activa. En una Finalizada o una Cancelada no aparece "Cancelar", y el servidor lo rechaza con "Solo se puede cancelar una regla activa.". Decisión del usuario.
- Ticket 12 (17/12/2026): la confirmación previa a cancelar dice "¿Cancelar Netflix?" y "No se van a generar vencimientos después de hoy. Lo ya registrado queda como está, y las vencidas se pueden seguir resolviendo. Para volver a activarla, editala.". Botones "Cancelar regla" y "Volver". Decisión del usuario.
- Ticket 12 (17/12/2026): al editar una regla Cancelada, el diálogo avisa arriba de los botones "Esta regla está cancelada. Al guardar, vuelve a estar activa desde hoy.". Decisión del usuario.
- Ticket 12 (17/12/2026): una regla Cancelada se ve con la etiqueta "Cancelada" en naranja, y el detalle muestra "Cancelada el 17/12/2026". Su columna "Próxima" muestra la Vencida más antigua si tiene alguna; si no, "Sin próximas fechas". "Cancelar" está en la pestaña Reglas (un botón por regla, al lado de Editar) y en el encabezado del detalle. Cancelar invalida siempre saldos, Transacciones y el dashboard, porque puede guardar el vencimiento de hoy con confirmación automática. Decisión del agente.
- Ticket 13 (17/12/2026): sin pagos, la confirmación dice "¿Eliminar Netflix?" y "Se eliminan la regla y sus vencimientos pendientes. No se puede deshacer.", con "Eliminar" en rojo y "Volver". Decisión del usuario.
- Ticket 13 (17/12/2026): con pagos, el aviso dice "Esta regla tiene 6 pagos registrados. Si solo querés que no vengan más, cancelala." y se elige una opción: "Conservar los pagos" (quedan como transacciones normales y se editan desde Transacciones, elegida por defecto), "Eliminar también los pagos" (los saldos de las cuentas cambian) o "Cancelar la regla en lugar de eliminarla". El botón dice "Eliminar", o "Cancelar regla" con esa opción. En un ingreso dice "cobros"; con uno solo, "1 pago registrado". Si la regla no está Activa, no se ofrece cancelarla ni aparece la frase "Si solo querés que no vengan más, cancelala.". Decisión del usuario.
- Ticket 13 (17/12/2026): las ocurrencias de una regla eliminada no se borran ni se marcan: se ocultan siempre con su regla (filtro de la ocurrencia, como las cuotas de una compra con tarjeta eliminada) y cada una conserva su `TransactionId`. La ocurrencia no tiene soft delete propio porque deshacer borra la fila (ticket 06). Decisión del usuario.
- Ticket 13 (17/12/2026): "Eliminar" está en la pestaña Reglas (un botón por regla, en rojo, al lado de Editar y Cancelar) y en el encabezado del detalle; al eliminar desde el detalle se vuelve a la pestaña Reglas. Los pagos conservados pasan a origen manual y empiezan a verse en Transacciones, los recientes y los ingresos y gastos del mes, que solo muestran manuales; los saldos no cambian. Decisión del agente.
- Ticket 14 (18/12/2026): se posterga hasta después de unir recurrentes a `main`. Cuentas y categorías eliminadas afectan también a otras partes (tarjetas, transacciones), así que se resuelven con un patrón común (H8), no solo para recurrentes. Está en la "Deuda conocida" del roadmap. Decisión del usuario.
- Ticket 15 (18/12/2026): el widget de próximos del dashboard muestra solo las reglas de la cuenta elegida en el selector del dashboard, como el saldo, los ingresos y gastos del mes y los últimos movimientos. Se compara con la cuenta que muestra la fila: la de la regla en una Programada y la de la copia en una Pendiente, como en los filtros de Próximos. Decisión del usuario.
- Ticket 15 (18/12/2026): el widget se llama "Próximos", como la pestaña de Recurrentes (antes "Próximos pagos", que no servía para un ingreso; el glosario evita "próximo vencimiento"). Cada fila muestra el ícono de la categoría, la descripción (link al detalle de la regla), los días que faltan como en Próximos ("Hoy", "Mañana", "En 5 días", "Hace 3 días"), la etiqueta de estado, el badge "3 vencidas" si la regla tiene más de una, el monto con signo y "Confirmar". Sin reglas: "Nada por pagar ni cobrar". "Ver todo" lleva a Recurrentes. Crear una regla sin confirmación automática ahora también invalida el dashboard. Decisión del agente.
- Ticket 15 (19/12/2026): corrige la primera versión del widget, que tomaba como próxima ocurrencia la Vencida más antigua (lectura literal del glosario: una Vencida es una Pendiente). El widget muestra hasta 5 reglas **Activas** (ni Canceladas ni Finalizadas, aunque tengan vencidas: son estados de fin). La fila de cada regla muestra lo de hoy sin resolver (Pendiente de hoy) o lo próximo Programado, con el ícono, la descripción, el estado de esa ocurrencia, la fecha relativa, el monto y "Confirmar", y la etiqueta "N vencidas" si tiene 1 o más. Ejemplo: el 01/01/2027, Internet (día 16) con el 16/12 sin pagar muestra el 16/01, Programada, "En 15 días", con "1 vencida". Decisión del usuario.
- Ticket 15 (19/12/2026): una regla Activa sin nada de hoy ni programado, pero con vencidas (un pago único vencido, o una regla cuyo fin ya pasó con el último sin pagar), muestra una fila sin ocurrencia: ícono, descripción, monto de la regla, "Sin próximas fechas" y "1 vencida", sin "Confirmar" (la descripción lleva al detalle, donde se resuelve). Esas filas van primero y después el resto por fecha. La fila se filtra por la cuenta que muestra: la de la ocurrencia, o la de la regla si no tiene. Decisión del usuario (la fila sin ocurrencia) y del agente (el orden y los textos).
- Ticket 15 (19/12/2026): la misma lectura del glosario está en la columna "Próxima" de la pestaña Reglas (ticket 09) y en la regla Cancelada (ticket 12), que muestran la Vencida más antigua en lugar de la próxima fecha. Queda para revisar después, junto con la definición de "Próxima ocurrencia" del glosario. Decisión del usuario.
- Ticket 15 (19/12/2026): cambia el orden del widget. Todo va por fecha (lo de hoy y lo próximo) y las reglas que solo tienen vencidas van al final, para que no tapen lo que viene. Ejemplo: con 5 pagos únicos vencidos y Netflix hoy, Netflix va arriba y las vencidas debajo, si hay lugar. Reemplaza "esas filas van primero" de la entrada anterior. Decisión del usuario.
- Tickets 09 y 12 (19/12/2026): se corrige la columna "Próxima" de Reglas y la regla Cancelada, con el mismo criterio que el widget del dashboard. La próxima ocurrencia es lo de hoy sin resolver o la Programada más cercana desde hoy; una Vencida nunca lo es (el glosario cambia su definición). El estado no cambia: una regla con solo Vencidas sigue Activa (C7), pero sin próxima ocurrencia. Ejemplo: el 01/01/2027, Internet (día 16) con el 16/12 sin pagar muestra "16/01" y "1 vencida"; un pago único vencido muestra "Sin próximas fechas" y "1 vencida". Una Cancelada muestra "Sin próximas fechas" y sus vencidas; si se canceló el día de un vencimiento, la Pendiente de hoy es su próxima ocurrencia hasta mañana, cuando pasa a ser una Vencida. Las reglas sin próxima ocurrencia (Finalizadas, Canceladas y Activas con solo Vencidas) van al final del listado. La fecha ya no se pinta de rojo, porque nunca es pasada. Decisión del usuario.
- Ticket 09 (19/12/2026): la cantidad de vencidas sale de debajo de "Próxima". En desktop es una columna "Vencidas" con el badge "N vencidas" del dashboard, vacía si no hay; en mobile es el mismo badge al lado del estado. Ahora que la próxima ocurrencia nunca es una Vencida, son dos datos independientes. El widget del dashboard, el detalle y Próximos no cambian. Decisión del usuario.
- Ticket 14 (21/12/2026): se reemplaza por una regla común para cuentas y categorías (H8): una cuenta o una categoría en uso no se puede eliminar, y una regla de cualquier estado o la copia de una ocurrencia guardada cuentan como uso. No hay reglas que cancelar ni copias con una cuenta o categoría eliminada; por eso el job ya no lee la categoría eliminada. Ver la "Deuda conocida" del roadmap. Decisión del usuario.
