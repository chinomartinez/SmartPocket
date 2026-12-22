# Transacciones recurrentes

Type: enhancement
Status: ready-for-agent

> Reemplaza a `archivo-v1/spec.md`. Fuente de las decisiones: `revision-diseno.md` (P1, H1-H37 y la pasada de coherencia C1-C14). Vocabulario: `GLOSSARY.md`. Decisiones de arquitectura: ADR-0004, ADR-0005 y ADR-0006.

## Problem Statement

Hoy SmartPocket solo registra movimientos que ya ocurrieron. El usuario no puede planificar el alquiler, el sueldo, un servicio o una suscripción, ni ver qué le toca pagar o cobrar. El widget de próximos del dashboard usa datos de ejemplo, y no hay un registro de qué se pagó, qué se omitió y qué quedó pendiente.

Ya existe una primera versión que crea reglas, calcula sus fechas y las lista. Pero se construyó sobre un diseño que la revisión cambió: el primer vencimiento como dato obligatorio, el tipo guardado en la regla, los días de gracia, las Pendientes que siguen a la plantilla y el cambio de patrón por "período". Si se sigue sobre esa base, cada ticket arrastra esos errores.

## Solution

Cada pago o cobro que se repite es una **regla**: una plantilla (cuenta, categoría, descripción, monto planificado), un patrón que dice cuándo vence, un fin opcional y, si el usuario quiere, confirmación automática.

Cada fecha de la regla es una **ocurrencia**. Mientras no llega su fecha, se calcula y se muestra como **Programada**. Cuando llega, se guarda como **Pendiente**, o como **Confirmada** si la regla tiene confirmación automática y el vencimiento se procesa ese mismo día. El usuario **resuelve** cada ocurrencia (la confirma con los datos reales o la omite), incluso por adelantado, y puede deshacer lo que resolvió.

Lo que ya sucedió no cambia al editar la regla (P1): editar solo afecta a las Programadas. Nada se omite ni se confirma tarde sin que el usuario lo vea.

En la sección **Recurrentes** hay dos pestañas. **Próximos** muestra arriba las Vencidas y debajo lo que viene en el período elegido. **Reglas** muestra todas las reglas con su estado. Cada regla tiene una página de detalle con sus vencidas, sus próximas fechas y su historial. El dashboard muestra las próximas ocurrencias con datos reales.

## User Stories

### Crear una regla

1. Como usuario, quiero crear una regla de gasto con cuenta, categoría, descripción, monto planificado y patrón, para planificar mis pagos.
2. Como usuario, quiero crear una regla de ingreso de la misma forma, para planificar mi sueldo y otros cobros.
3. Como usuario, quiero que el tipo (ingreso o gasto) salga de la categoría elegida, para no poder crear un gasto con una categoría de ingreso.
4. Como usuario, quiero un selector Ingreso / Gasto que filtre las categorías y borre la elegida si lo cambio, para elegir rápido la categoría correcta.
5. Como usuario, quiero crear un pago único con una "Fecha", para planificar una patente o un gasto que no se repite.
6. Como usuario, quiero elegir frecuencia diaria, semanal, mensual o anual, para adaptar la regla a cada obligación.
7. Como usuario, quiero definir "cada N" (hasta 99), para representar cada 2 semanas o cada 3 meses.
8. Como usuario, quiero elegir uno o más días de la semana, para representar lunes, miércoles y viernes, o de lunes a viernes.
9. Como usuario, quiero elegir uno o más días del mes con chips y "+ Agregar día", para representar los pagos del 1 y del 15.
10. Como usuario, quiero que un día que no existe en el mes se ajuste al último día, para que "día 31" signifique "último día del mes".
11. Como usuario, quiero indicar "Comienza el" (hoy por defecto), para decir desde cuándo corre la regla sin tener que acertar el primer vencimiento.
12. Como usuario, quiero que en las reglas semanales y mensuales el primer vencimiento sea el primer día elegido a partir de "Comienza el", para no recibir errores por elegir una fecha que no coincide.
13. Como usuario, quiero que en las reglas diarias y anuales "Comienza el" sea el primer vencimiento, para que "cada año desde el 16/11" venza el 16/11.
14. Como usuario, quiero que "Comienza el" no pueda ser una fecha pasada, para que nunca se generen vencimientos pasados; lo que ya venció lo cargo como transacción normal.
15. Como usuario, quiero elegir "Termina: Nunca / Hasta una fecha / Después de N veces" (hasta 1000), para limitar préstamos y planes de cuotas.
16. Como usuario, quiero que "Termina el" esté incluido, para que "hasta el 16/06" incluya el 16/06.
17. Como usuario, quiero que "Termina el" sea un límite y no un vencimiento, para que con día 16 y fin el 10/06 el último vencimiento sea el 16/05.
18. Como usuario, quiero que un patrón sin ninguna fecha muestre en rojo, debajo de "Termina el", "entre esas fechas no hay vencimientos", y que no deje guardar, para corregirlo antes de crear algo inútil.
19. Como usuario, quiero que cada error del patrón aparezca solo debajo del campo que está mal, como en el resto de los formularios, para saber qué corregir.
20. Como usuario, quiero un preview que destaque el primer vencimiento ("Primer vencimiento: viernes 2 de enero") y muestre los siguientes, para confirmar que el patrón es el que quiero.
21. Como usuario, quiero que el preview diga en gris "Completá el patrón para ver las fechas" mientras el patrón no es válido, para no ver dos veces el mismo error.
22. Como usuario, quiero prender la confirmación automática, con la leyenda "Se confirma sola el día del vencimiento. Si ese día no se pudo, queda pendiente para que la confirmes vos", para entender qué pasa si falla.
23. Como usuario, quiero que si la regla vence hoy, el vencimiento aparezca en el momento como Pendiente (o Confirmada si tiene confirmación automática), para no esperar al job.

### Ver lo que viene

24. Como usuario, quiero una sección "Recurrentes" en el menú con las pestañas Próximos y Reglas, para tener todo en un lugar.
25. Como usuario, quiero ver arriba de Próximos todas mis Vencidas, cualquiera sea el período elegido, porque son tareas pendientes y no historia.
26. Como usuario, quiero ver debajo lo que viene en el período elegido (Hoy, Próximos 7, 30, 90, 180 o 365 días, o Personalizado hasta una fecha; por defecto Próximos 7 días), siempre contado desde hoy, para saber qué me toca pagar o cobrar.
27. Como usuario, quiero que lo resuelto por adelantado siga en su fecha con su etiqueta, para ver que ya está hecho.
28. Como usuario, quiero distinguir Programada, Pendiente, Vencida, Confirmada y Omitida con una etiqueta de color, para entender el estado de cada ocurrencia.
29. Como usuario, quiero ver en cada fila el ícono y color de la categoría, la descripción, la cuenta, la fecha, el monto (planificado si no está confirmada, real si lo está), el estado y los días que faltan, para priorizar.
30. Como usuario, quiero filtrar Próximos por tipo, cuenta, categoría y texto, para encontrar un vencimiento puntual.
31. Como usuario, quiero un mensaje claro cuando no hay nada en el período, para no pensar que algo falló.
32. Como usuario, quiero ver en la pestaña Reglas todas las reglas con su estado (Activa, Cancelada o Finalizada), en grilla en desktop y en tarjetas en mobile, para administrarlas.
33. Como usuario, quiero filtrar las reglas por estado, tipo, cuenta, categoría y texto, para encontrar una regla cancelada o finalizada.
34. Como usuario, quiero que una regla esté Activa mientras le quede algo por resolver y Finalizada cuando no le quede nada, aunque tenga pagos con fecha futura, para saber cuáles siguen en curso.

### Detalle de la regla

35. Como usuario, quiero abrir el detalle de una regla en su propia página ("Recurrentes › Netflix") desde Próximos, desde Reglas y desde el dashboard, para ver todo lo de esa regla.
36. Como usuario, quiero ver en el detalle los datos de la regla, su patrón, su "Comienza el", su fin y el sello "Autoconfirmación", para recordar cómo está armada.
37. Como usuario, quiero ver en el detalle las Vencidas de la regla con "Omitir todas las vencidas", para no acumularlas.
38. Como usuario, quiero ver las próximas fechas de la regla, incluidas las resueltas por adelantado en su lugar, para saber qué viene.
39. Como usuario, quiero ver el historial de la regla (lo que tiene fecha anterior a hoy) con el mismo filtro de período que Transacciones, para saber qué pagué y qué omití.
40. Como usuario, quiero ver en el historial si una ocurrencia se confirmó a mano o automáticamente, para mantener el control.

### Resolver ocurrencias

41. Como usuario, quiero confirmar una Pendiente o Vencida en un diálogo precargado con la copia de la plantilla (monto, fecha de pago, cuenta, categoría y descripción), para registrar el pago real.
42. Como usuario, quiero que la fecha de pago venga con hoy y no pueda ser posterior a hoy, igual que una transacción normal.
43. Como usuario, quiero cambiar la categoría solo por otra del mismo tipo, para que un gasto no se convierta en ingreso.
44. Como usuario, quiero un aviso si elijo una cuenta con otra moneda ("estás pasando de 100k pesos a 100k dólares"), para no equivocarme de cuenta.
45. Como usuario, quiero que el botón diga "Registrar pago" o "Registrar cobro" según el tipo, para saber qué estoy haciendo.
46. Como usuario, quiero confirmar u omitir por adelantado cualquier fecha que veo, para registrar un pago que ya hice antes del vencimiento.
47. Como usuario, quiero omitir una Programada, Pendiente o Vencida con una confirmación ("¿Omitir el vencimiento del 16/10? No se creará ninguna transacción."), para dejar constancia de que no se pagó.
48. Como usuario, quiero "Omitir todas las vencidas" de una regla, para limpiar de una vez lo que no voy a pagar.
49. Como usuario, quiero confirmar directamente una Omitida, para registrar un pago que sí hice.
50. Como usuario, quiero omitir directamente una Confirmada, que borra su transacción después de pedirme confirmación, para corregir un pago que no hice.
51. Como usuario, quiero deshacer una Confirmada u Omitida, que vuelve a Pendiente si su fecha ya llegó o a Programada si todavía no llegó, para arrepentirme sin perder la ocurrencia.
52. Como usuario, quiero que deshacer una Confirmada pida confirmación y borre la transacción, porque cambia mis saldos.
53. Como usuario, quiero que, si deshago algo que la regla ya no genera, me avise "Esta fecha ya no está en la regla; al deshacer, desaparece", para no perderlo sin saberlo.
54. Como usuario, quiero editar la transacción de una Confirmada desde la ocurrencia, en el mismo diálogo que al confirmar pero con "Guardar cambios", para corregir el monto o la fecha.
55. Como usuario, quiero que la transacción de una ocurrencia no se pueda editar ni eliminar desde Transacciones, para que no se desincronice de la ocurrencia.
56. Como usuario, quiero que una confirmación afecte los saldos, el dashboard y Transacciones en el momento, para ver los números al día.

> Las historias 55 y 56 se cumplen en parte en esta feature. Los saldos se actualizan, pero Transacciones, los recientes y los ingresos y gastos del mes muestran solo transacciones manuales. Que muestren todos los orígenes es una feature aparte, posterior a esta: ver "Deuda conocida" en `docs/planning/roadmap.md`.

### Confirmación automática

57. Como usuario con confirmación automática, quiero que el vencimiento se confirme solo ese día, con el monto planificado y la fecha de pago igual al vencimiento, para no tener que hacerlo a mano.
58. Como usuario, quiero que, si ese día no se pudo procesar (servidor caído), quede Pendiente con la marca "No se pudo confirmar automáticamente", para que la confirme yo y no se registre un pago con una fecha que quizá no fue.
59. Como usuario, quiero que nada pase solo a Omitida, para no perder de vista una deuda.
60. Como usuario, quiero que, si deshago una confirmación automática, el sistema no la vuelva a confirmar, para que mi corrección se respete.
61. Como usuario, quiero ver el sello "Confirmada automáticamente" en las ocurrencias que se confirmaron solas, para saber cuáles revisar.
62. Como usuario, quiero que prender o apagar la confirmación automática afecte solo a los vencimientos que todavía no llegaron.

### Editar, cancelar y eliminar

63. Como usuario, quiero editar la plantilla, el patrón, "Comienza el", el fin y la confirmación automática de una regla, para mantenerla al día.
64. Como usuario, quiero que editar la regla no cambie nada de lo ya guardado (ni siquiera las Pendientes), para que el historial sea confiable; si una Vencida tiene el monto viejo, lo corrijo al confirmarla.
65. Como usuario, quiero que al editar "Comienza el" venga con la fecha actual de la regla y pueda dejarla o cambiarla por hoy o una fecha posterior, para extender cuotas sin mover el día o arrancar de nuevo cuando cambio el patrón.
66. Como usuario, quiero que "Después de N veces" cuente todos los vencimientos desde "Comienza el" (pagados, omitidos o del hueco), para que doce cuotas sean doce vencimientos.
67. Como usuario, quiero que, si el patrón nuevo cae en una fecha ya guardada, esa ocurrencia quede como está y cuente para el fin, para no tener dos pagos el mismo día.
68. Como usuario, quiero poder poner un fin anterior a algo ya resuelto, para cortar una regla sin perder lo que pagué.
69. Como usuario, quiero cancelar una regla para que deje de generar fechas posteriores a hoy, sin perder su historial ni lo resuelto por adelantado.
70. Como usuario, quiero que lo vencido de una regla cancelada se pueda seguir confirmando u omitiendo, para resolver lo que ya pasó.
71. Como usuario, quiero volver a activar una regla cancelada o finalizada editándola, para retomar una suscripción sin crear otra regla.
72. Como usuario, quiero que las fechas en las que la regla no estuvo activa no aparezcan como vencidas, y que el historial muestre ese hueco.
73. Como usuario, quiero que al eliminar una regla con pagos se me avise ("Esta regla tiene N pagos registrados. Si solo querés que no vengan más, cancelala.") y pueda conservar sus transacciones como normales, eliminarlas también o cancelar la regla, para decidir qué pasa con mis saldos.
74. Como usuario, quiero que al eliminar la regla se eliminen sus Pendientes y Vencidas, porque ya no tienen sentido.

### Cuentas y categorías eliminadas

75. Como usuario, quiero que al eliminar una cuenta o una categoría que usa una regla activa se me avise y la regla se cancele, para que no se generen movimientos imposibles.
76. Como usuario, quiero confirmar una Vencida cuya cuenta o categoría se eliminó, eligiendo otra en el diálogo (el campo aparece vacío, con el aviso "La cuenta original fue eliminada" o "La categoría original fue eliminada"), para registrar el pago igual.
77. Como usuario, quiero que al volver a activar una regla con una cuenta o categoría eliminada se me pida elegir otra, para que no quede rota.

### Dashboard

78. Como usuario, quiero ver en el dashboard hasta cinco reglas activas con lo de hoy o lo próximo, con el ícono, la descripción, la fecha relativa, el monto y el estado, para tener el panorama al abrir la app.
79. Como usuario, quiero ver la cantidad de vencidas de una regla cuando tiene una o más, para no olvidarme de ninguna.
80. Como usuario, quiero confirmar rápido desde el dashboard con el mismo diálogo, para no navegar a otra pantalla.
81. Como usuario, quiero ir del dashboard al detalle de la regla o a la página completa con "Ver todo", para ver más.

### Fechas

82. Como usuario, quiero que "hoy" y el job usen la zona horaria configurada, para que un vencimiento del 16 no se adelante al 15.
83. Como usuario, quiero que el sistema guarde las ocurrencias al vencer aunque no abra la app y que se ponga al día al arrancar si estuvo apagado, sin duplicar nada, para encontrar la realidad cuando vuelvo.
84. Como usuario, quiero poder confirmar el vencimiento de hoy aunque todavía se vea como Programada (antes de las 00:10), para no esperar al job.

## Implementation Decisions

### Regla

- La regla mantiene su nombre de código actual (`RecurringTransaction`). Guarda la **plantilla** (cuenta, categoría, descripción y monto planificado), el **patrón** (frecuencia, intervalo, días de la semana o del mes, "Comienza el" y fin), la confirmación automática y, si se canceló, la **fecha de cancelación**.
- **Se quita el campo de tipo (ingreso/gasto)**. El tipo sale de la categoría (H2). El backend valida que la categoría exista. Al editar la regla se puede elegir una categoría de cualquier tipo, porque el selector Ingreso / Gasto solo filtra (H32); las ocurrencias guardadas conservan su copia.
- **El primer vencimiento deja de guardarse y pasa a guardarse "Comienza el"** (ADR-0006). Desaparecen la validación "el primer vencimiento debe caer en uno de los días elegidos" y el límite de 12 meses hacia atrás.
- **Estado de la regla.** Solo se guarda la cancelación. El estado se calcula:
  - **Cancelada** si tiene fecha de cancelación;
  - si no, **Activa** si le queda alguna ocurrencia Programada o Pendiente;
  - si no, **Finalizada** (C7).
- **Fecha desde la que genera.** La regla guarda desde qué fecha puede generar ocurrencias: hoy, cada vez que se crea o se edita. Así, las fechas entre "Comienza el" y la creación o edición, o las del período en que estuvo cancelada, nunca se generan (el hueco, H6), aunque cuenten para "después de N veces".
- **Límites:** intervalo de 1 a 99 y cantidad de 1 a 1000 (H14).

### Calendario

- Sigue siendo la función pura del dominio que ya existe (ADR-0006).
- **Semanal y mensual:** el primer vencimiento es el primer día elegido a partir de "Comienza el". **Diaria y anual:** "Comienza el" es el primer vencimiento. **Única:** una sola fecha, la "Fecha".
- El "cada N" se cuenta desde el primer vencimiento (H12). "Después de N veces" cuenta los vencimientos desde "Comienza el", sin importar si se generaron, se pagaron o se omitieron (H35). "Termina el" está incluido (H13).
- Se mantienen el ajuste del día inexistente al último del mes, la eliminación de fechas repetidas y el año bisiesto.
- **Patrón sin fechas:** si el calendario no tiene ninguna fecha desde "Comienza el", es un error de validación sobre el campo "Termina el" (H16, H34). Al editar, un fin que deja todo en el pasado no es un error: la regla queda Finalizada (H28).

### Línea de tiempo de una regla

- Función pura que combina el calendario con las ocurrencias guardadas. Recibe la regla, sus ocurrencias guardadas y la fecha de hoy, y devuelve cada ocurrencia con su estado.
- **Programada:** una fecha del calendario mayor o igual a hoy, que no supera la fecha de cancelación y que no tiene ocurrencia guardada.
- **Guardada** (Pendiente, Confirmada u Omitida): siempre aparece en su fecha, esté o no en el calendario actual (C10). Una fecha guardada ocupa su lugar y cuenta para el fin (C9). Para "Después de N veces" cuentan las guardadas desde "Comienza el", también las que caen fuera del calendario actual. Las Programadas son las próximas fechas del calendario desde hoy sin ocurrencia guardada, como mucho N menos las guardadas, y nunca después de la fecha N del calendario: lo guardado no deja huecos y las fechas sin nada guardado (el hueco) no estiran la regla. Ejemplo: 3 guardadas del día 10 y el patrón cambiado al día 15 el 16/03 → 9 Programadas, del 15/04 al 15/12. Las anteriores a "Comienza el" no cuentan.
- **Vencida:** una Pendiente con fecha anterior a hoy. Es una etiqueta, no un estado.
- La misma función alimenta Próximos, el detalle, el dashboard y el estado de la regla.

### Ocurrencia

- Entidad nueva. Se identifica por regla + vencimiento, con un índice único (una ocurrencia por día).
- **Estados guardados:** Pendiente, Confirmada u Omitida. Programada no se guarda.
- **Copia de la plantilla:** cuenta, categoría, descripción y monto planificado en el momento de guardarse. No cambia nunca: ni al editar la regla ni al resolverla (H24, H25).
- Si está Confirmada: la transacción asociada y **"Confirmada por"** (manual o automática).
- **Marca "No se pudo confirmar automáticamente":** la pone el sistema al crearla como Pendiente porque la regla tiene confirmación automática y el vencimiento se procesó tarde. Confirmarla u omitirla a mano la quita. Deshacer no la agrega ni la quita (C13): si se deshace después de resolverla, vuelve a Pendiente sin la marca.
- **No hay motivo de omisión** (C6).
- Se guarda por cuatro caminos:
  - el job o la puesta al día, cuando llega su fecha;
  - una acción del usuario sobre una Programada (confirmar u omitir por adelantado, H20);
  - crear o editar una regla que vence hoy (H18, C12);
  - el paso previo a editar o cancelar, que guarda los vencimientos ya llegados que faltaban, con los datos viejos.

### Procesar vencimientos (servicio compartido)

- Un solo servicio de dominio o aplicación procesa una regla para una fecha de hoy. Para cada fecha del calendario que:
  - no es anterior a la fecha desde la que genera la regla,
  - no es posterior a hoy,
  - no es posterior a la fecha de cancelación,
  - y no tiene ocurrencia guardada,

  crea la ocurrencia con la copia de la plantilla.
  - Si la fecha es **hoy** y la regla tiene confirmación automática: queda **Confirmada** (automática). La transacción se crea con el monto planificado, la fecha de pago igual al vencimiento y la cuenta, categoría y descripción de la copia.
  - Si la fecha es **anterior a hoy** y la regla tiene confirmación automática: queda **Pendiente con la marca**.
  - Sin confirmación automática: queda **Pendiente**.
- **Nunca modifica una ocurrencia que ya existe** (H36). Es idempotente gracias al índice único y a que todo ocurre dentro de una transacción de base de datos.
- Lo usan el job, la puesta al día al arrancar, y los handlers de crear, editar y cancelar.

### Job

- Servicio en segundo plano que corre todos los días a las **00:10** de la zona horaria configurada, y una vez al arrancar el servidor para ponerse al día (ADR-0005).
- Procesa todas las reglas no eliminadas, incluidas las canceladas, hasta su fecha de cancelación.
- **"Hoy" sale siempre del reloj del usuario que ya existe** (`UserClock`, basado en `TimeProvider` y en la zona horaria configurada). La zona horaria es fija en la configuración (H37).
- Los GET nunca escriben.

### Acciones sobre la regla

- **Crear:** valida la plantilla y el patrón, con "Comienza el" igual o posterior a hoy. Fija la fecha desde la que genera en hoy y procesa hoy (H18).
- **Editar:** valida igual que crear, salvo dos cosas:
  - "Comienza el" puede quedar como estaba (aunque sea pasada) o cambiarse a hoy o una fecha posterior (C8);
  - "Termina el" (fecha) puede quedar como estaba (aunque sea pasada) o cambiarse a hoy o una fecha posterior, y no puede ser anterior a "Comienza el" (C8, corregida en el ticket 11).

  Pasos:
  1. procesa hoy con los datos viejos;
  2. aplica el cambio;
  3. si la regla estaba cancelada, quita la cancelación (H10);
  4. fija la fecha desde la que genera en hoy;
  5. procesa hoy con los datos nuevos (C12).

  Las ocurrencias guardadas no se tocan (H23, H24). Volver a activar una regla con una cuenta o categoría eliminada exige elegir otra que exista (C14); desde el 21/12/2026 no puede pasar, porque una cuenta o categoría en uso no se puede eliminar.
- **Cancelar:** procesa hoy y fija la fecha de cancelación en hoy. Lo guardado, también lo resuelto por adelantado, se conserva (H9, C10).
- **Eliminar:** es un soft delete. Si la regla tiene Confirmadas, el usuario elige entre dos opciones (H27):
  - **Conservar las transacciones:** pasan a origen manual y se editan y eliminan desde Transacciones. La ocurrencia eliminada conserva su relación con la transacción (`TransactionId`) como registro de dónde vino el pago.
  - **Eliminarlas también:** soft delete de las transacciones.

  En los dos casos se eliminan las ocurrencias de la regla, también las Pendientes y Vencidas. La ocurrencia no tiene soft delete propio (deshacer borra la fila): queda guardada y se oculta siempre con su regla eliminada (filtro de la ocurrencia, ticket 13).
- **Omitir todas las vencidas:** pasa a Omitida todas las Pendientes de la regla con fecha anterior a hoy.

### Acciones sobre una ocurrencia

- Las acciones identifican la ocurrencia por **regla + vencimiento**, así funcionan igual para una Programada (que no tiene fila) que para una guardada. Para una Programada, se valida que la fecha esté en la línea de tiempo de la regla como Programada.

| Acción | Desde | Resultado |
|---|---|---|
| Confirmar | Programada, Pendiente, Omitida | Confirmada (manual) con transacción. Si era Programada, la ocurrencia se guarda con la copia de la plantilla en ese momento. |
| Omitir | Programada, Pendiente | Omitida. Si era Programada, se guarda con la copia. |
| Omitir | Confirmada | Soft delete de la transacción; queda Omitida (C5). |
| Deshacer | Confirmada, Omitida | Si es Confirmada, soft delete de la transacción. Si el vencimiento ya llegó, vuelve a Pendiente (la fila se conserva). Si no llegó, se borra la fila: vuelve a ser Programada o desaparece si la regla ya no genera esa fecha (H36, C10). |
| Editar la transacción | Confirmada | Actualiza la transacción asociada. La copia y el vencimiento no cambian. Pasa a "Confirmada por" manual, aunque se haya confirmado sola. |

- **Datos de confirmar y editar la transacción** (H22, H25, H31):
  - monto mayor a cero;
  - fecha de pago no posterior a hoy;
  - una cuenta que exista;
  - una categoría que exista y sea del mismo tipo que la categoría de la copia (H26);
  - descripción.
- Las transacciones de una ocurrencia tienen un **origen nuevo**: "transacción recurrente", un valor nuevo en el enum y en la tabla de orígenes. Llevan categoría y se crean con un factory propio.
- **Las transacciones generales no se pueden editar ni eliminar** si la transacción pertenece a una ocurrencia de una regla no eliminada. El backend lo rechaza con el error habitual y la pantalla de Transacciones oculta esas acciones (H25, RN-12).

### Cuentas y categorías eliminadas

> Reemplazado (21/12/2026): una cuenta o una categoría en uso no se puede eliminar, y una regla o la copia de una ocurrencia cuentan como uso. Lo que proponía el ticket 14 (cancelar las reglas al eliminar, elegir otra cuenta o categoría al confirmar o al volver a activar) ya no hace falta. Ver "Cuenta o categoría eliminada" en la "Deuda conocida" de `docs/planning/roadmap.md`.

- Eliminar una cuenta o una categoría que usa una regla (de cualquier estado) o la copia de una ocurrencia guardada se rechaza. El diálogo de eliminar dice qué la usa.

### API

Todas las rutas son relativas a `/api`. Los errores usan el pipeline existente de `ToActionResult()` y `ProblemDetails`. Los errores de validación del patrón llevan el nombre del campo, para mostrarlos debajo de ese campo.

- **Reglas:**
  - listar (con estado, tipo, próxima ocurrencia y cantidad de vencidas; la próxima ocurrencia nunca es una Vencida, y las reglas sin próxima ocurrencia van al final);
  - detalle;
  - crear;
  - editar;
  - cancelar;
  - eliminar (con la opción conservar o eliminar las transacciones);
  - omitir todas las vencidas;
  - historial de una regla con filtro de período (desde/hasta).
- **Detalle de la regla:** los datos de la regla, sus Vencidas, sus próximas fechas y la cantidad de pagos registrados (para la advertencia de eliminar). Las próximas fechas son las primeras 5 desde hoy, más cualquier ocurrencia resuelta por adelantado que quede más lejos.
- **Próximos:** recibe la fecha "hasta" del período y los filtros (tipo, cuenta, categoría, texto). Devuelve todas las Vencidas y las ocurrencias desde hoy hasta esa fecha, de todas las reglas no eliminadas. Las Programadas no tienen id de ocurrencia; todas se identifican por regla + vencimiento.
- **Dashboard:** hasta 5 reglas Activas de la cuenta elegida en el dashboard, cada una con lo de hoy sin resolver (la Pendiente de hoy) o lo próximo Programado, y su cantidad de vencidas. Ordenadas por fecha. Una regla Activa que solo tiene vencidas va sin ocurrencia y al final, para no tapar lo que viene.
- **Ocurrencia:** confirmar, omitir, deshacer y editar la transacción, identificadas por regla + vencimiento.
- **Preview:** se mantiene el endpoint actual, adaptado: recibe el patrón con "Comienza el" y devuelve el primer vencimiento y los siguientes, sin guardar nada. Es la única fuente del cálculo para el formulario.

### Frontend

- **Navegación:** la entrada del menú "Próximos" pasa a ser **"Recurrentes"**, con las pestañas Próximos y Reglas (H29). Hay una ruta propia para el detalle de la regla (H30).
- **Próximos:**
  - bloque de Vencidas arriba;
  - lista del período debajo;
  - filtros de período (Hoy / Próximos 7 días / Próximos 30 días / Próximos 90 días / Próximos 180 días / Próximos 365 días / Personalizado, por defecto Próximos 7 días), tipo, cuenta, categoría y búsqueda;
    - los días se cuentan incluyendo hoy: "Próximos 7 días" con hoy 13/12 llega al 19/12;
    - "Personalizado" elige solo la fecha "hasta" (siempre empieza hoy), sin límite por ahora;
    - es un filtro propio de Próximos: el historial del detalle usa el de Transacciones;
  - acciones por estado, según la tabla de C5;
  - link a la regla;
  - estado vacío.
- **Reglas:** grilla en desktop y tarjetas en mobile, con filtros de estado, tipo, cuenta, categoría y búsqueda, y las acciones crear, editar, cancelar, eliminar y ver detalle.
- **Detalle:**
  - datos de la regla y sello "Autoconfirmación";
  - Vencidas con "Omitir todas las vencidas";
  - próximas fechas;
  - historial con el filtro de período de Transacciones;
  - acciones Editar, Cancelar y Eliminar, con la advertencia de H27.
- **Diálogo de regla** (crear y editar, H31):
  - selector Ingreso / Gasto como filtro;
  - campos "Comienza el" ("Fecha" en la única), "Termina: Nunca / Hasta una fecha / Después de N veces" y "Termina el";
  - errores debajo de cada campo;
  - preview con el primer vencimiento destacado, o "Completá el patrón para ver las fechas";
  - leyenda de la confirmación automática;
  - aviso de cambio de moneda.

  Se mantienen los chips de días del mes con "+ Agregar día". No se preselecciona ningún día.
- **Diálogo de ocurrencia** (confirmar y editar, H31):
  - monto, fecha de pago, cuenta, categoría del mismo tipo y descripción, precargados con la copia de la plantilla, o con la transacción si se está editando;
  - aviso de moneda;
  - aviso de cuenta o categoría eliminada;
  - botón "Registrar pago" o "Registrar cobro" al confirmar, y "Guardar cambios" al editar.
- **Confirmaciones explícitas** para omitir, deshacer (con el aviso de C10 si corresponde), omitir una confirmada y eliminar la regla.
- **Etiquetas de estado** con la paleta semántica existente: Programada (slate), Pendiente (ámbar), Vencida (rojo), Confirmada (verde) y Omitida (gris). Además, los sellos "Confirmada automáticamente" y "No se pudo confirmar automáticamente".
- **Dashboard:** el widget reemplaza los datos de ejemplo. Muestra hasta 5 filas de reglas Activas de la cuenta elegida en el selector del dashboard, el contador de vencidas desde 1, "Sin próximas fechas" (sin "Confirmar") en una regla que solo tiene vencidas, "Confirmar" con el mismo diálogo, link al detalle de la regla, "Ver todo", y estados de carga, vacío y error.
- **Datos del servidor** con TanStack Query, con una factory de query keys propia.
  - Toda mutación que crea, cambia o borra transacciones invalida `recurring`, `transactions`, `accounts` y `dashboard`: confirmar, omitir una confirmada, deshacer, editar la transacción, eliminar con transacciones, y crear o editar si se autoconfirmó hoy.
  - Las demás invalidan `recurring` y `dashboard`.
- Formularios con React Hook Form y Zod. Los errores del API se muestran con `useFormErrorHandler`.

## Testing Decisions

- **Qué es un buen test:** prueba el comportamiento que se ve desde afuera (lo que queda guardado y lo que devuelve la consulta), no cómo está hecho por dentro. Tiene un solo `Act`, fechas fijas, ninguna dependencia del reloj real y ninguna reflexión.
- **Punto principal: las acciones de punta a punta contra la base de prueba.** Son tests de integración de los handlers con `IntegrationTestFixture` (SQLite en memoria), con un `TimeProvider` fijo para el reloj del usuario, marcados `[IntegrationTest]`. Cubren:
  - crear (incluido el vencimiento de hoy, con y sin confirmación automática);
  - editar (lo guardado no cambia; "Comienza el" conservado o movido; hueco; fecha guardada que cuenta para el fin; volver a activar);
  - cancelar (lo resuelto por adelantado se conserva);
  - eliminar (con las dos opciones);
  - confirmar, omitir y deshacer desde cada estado, según la tabla de acciones;
  - confirmar y omitir por adelantado;
  - editar la transacción;
  - omitir todas las vencidas;
  - el bloqueo de editar desde Transacciones;
  - cuenta o categoría eliminada;
  - el servicio de procesar vencimientos y el job: mismo día, tarde con marca, puesta al día sin duplicar, nunca toca lo existente;
  - las consultas de Próximos, detalle, historial y dashboard.
- **Calendario y línea de tiempo** (funciones puras), con `[Theory]` y fechas fijas:
  - "Comienza el" en cada frecuencia;
  - "cada N" desde el primer vencimiento;
  - conteo desde "Comienza el";
  - fin incluido;
  - fin de mes, año bisiesto y días que colapsan;
  - patrón sin fechas;
  - estados de la línea de tiempo y estado de la regla.
- **Validators** con `TestValidateAsync`, incluidos los nombres de campo de los errores del patrón.
- **Frontend** (Vitest en entorno node):
  - schema Zod del formulario (reglas del patrón, "Comienza el", "Termina el");
  - funciones puras de etiquetas, estados, acciones por estado y fechas relativas;
  - services con `vi.mock` del cliente HTTP (URL, método, payload y mapeo), con timers falsos para "hoy".
- **No se testean:** controllers ni endpoints, DOM, componentes, hooks ni E2E. La UI se verifica a mano.
- **Tests existentes que sirven de modelo:**
  - de la feature: los de calendario, crear, listar y preview;
  - de otras features: `AccountCreateCommandHandlerIntegrationTests`, `CategoryReorderCommandHandlerIntegrationTests`;
  - del frontend: `recurrencePattern.test.ts`, `recurringTransactionSchema.test.ts` y `recurringTransactionService.test.ts`.

## Out of Scope

- Recordatorios y notificaciones, y si se basan en "Comienza el" / "Termina el" o en los vencimientos.
- Zona horaria configurable por el usuario y viajes (H37).
- Un patrón general de eliminación para todo lo que depende de cuentas y categorías (H8).
- Vencimientos con hora y más de una ocurrencia por día.
- "Segundo martes del mes", semanas del mes, ajuste a día hábil y RRULE.
- Pausa temporal: se cancela y se vuelve a activar editando.
- Historial general de todas las reglas: los pagos ya están en Transacciones.
- Balance proyectado, conversión de moneda y reglas compartidas.
- Pagos automáticos fuera de la confirmación automática y sincronización bancaria.
- Tests de controllers, de DOM, de componentes, de hooks y E2E.

## Further Notes

### Punto de partida: lo ya hecho (tickets 01 y 02 de `archivo-v1/`)

- **Se reutiliza:**
  - la entidad de la regla y su configuración de EF;
  - el calendario como función pura, con sus tests de fin de mes y bisiesto;
  - el validador del patrón;
  - crear, listar y preview;
  - el reloj del usuario;
  - los campos del patrón y los chips de días del mes en el formulario;
  - el service y los hooks del frontend.
- **Se cambia:**
  - el primer vencimiento pasa a ser "Comienza el" (migración);
  - se quita el tipo de la regla (migración; el tipo sale de la categoría);
  - se quitan la validación del primer vencimiento dentro del patrón y el límite de 12 meses;
  - el conteo pasa a contarse desde "Comienza el";
  - "Comienza el" no puede ser pasado;
  - el patrón sin fechas se informa sobre "Termina el";
  - el preview muestra el primer vencimiento y ya no muestra errores;
  - los textos del fin pasan a ser "Nunca / Hasta una fecha / Después de N veces";
  - no se preselecciona ningún día;
  - el menú y la página pasan a "Recurrentes".
- **Se agrega:** todo lo demás de esta spec.

### Casos borde

Reemplaza la sección 10 del diseño archivado.

| Caso | Comportamiento |
|---|---|
| Regla nueva que vence hoy | Aparece en el momento: Pendiente, o Confirmada si tiene confirmación automática. |
| Regla editada que vence hoy | Igual que al crear (C12). |
| "Comienza el" en una fecha pasada al crear | No se permite; lo vencido se carga como transacción normal. |
| Patrón sin ninguna fecha | Error debajo de "Termina el"; no se guarda. |
| Servidor caído varios días | La puesta al día crea las que faltan como Pendientes, con la marca si la regla tiene confirmación automática. No se autoconfirma tarde. |
| Vencimiento de hoy antes de las 00:10 | Se ve como Programada y se puede confirmar u omitir. |
| Confirmación automática con un monto distinto del real | Se edita la transacción desde la ocurrencia. |
| Deshacer una confirmación automática el mismo día | Queda Pendiente, sin marca; el job no la vuelve a confirmar. |
| Deshacer algo resuelto por adelantado | Vuelve a Programada; el día del vencimiento el job la procesa normalmente. |
| Deshacer algo que la regla ya no genera | Desaparece, con un aviso previo. |
| Cambio de patrón con una Vencida del patrón viejo | La Vencida queda; el usuario la resuelve. Si no quiere dos pagos ese mes, omite una o pone "Comienza el" más adelante. |
| Cambio de patrón que cae en una fecha ya guardada | La guardada queda como está y cuenta para el fin. |
| Subir el monto con una Vencida | La Vencida conserva el monto viejo; se corrige al confirmarla. |
| Fin anterior a algo ya resuelto | Lo resuelto queda; no hay más fechas después del fin. |
| Cancelar con pagos por adelantado | Los pagos quedan. |
| Volver a activar una regla cancelada | Las fechas del período cancelado no aparecen; con fin por cantidad, cuentan. |
| Cuenta o categoría eliminada | Se avisa y la regla se cancela; lo vencido se confirma eligiendo otra. |
| Eliminar una regla con pagos | Advertencia: conservar las transacciones, eliminarlas o cancelar la regla. |
| Ingresos | Mismo flujo; cambian el signo y los textos de cobro. |

### Otros

- FR27 del roadmap se reinterpreta: el job guarda las ocurrencias al vencer, y la confirmación automática es opcional.
- El diseño funcional y la spec anteriores quedan en `archivo-v1/` como historia. Donde choquen con esta spec, manda esta spec.
