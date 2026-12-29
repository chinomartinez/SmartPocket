# SmartPocket

Aplicación de finanzas personales: cuentas, categorías, transacciones, transferencias,
recordatorios de pago, dashboard con métricas y transacciones recurrentes.

## Conceptos generales

**Transacción**:
Movimiento real de dinero en una cuenta. Impacta el balance.
_Avoid_: movimiento, operación

**Recordatorio**:
Notificación sobre un vencimiento próximo. Es una funcionalidad aparte de las transacciones
recurrentes.
_Avoid_: alerta, aviso

## Transacciones

**Origen**:
De dónde viene una **Transacción**: manual, de una ocurrencia, transferencia, pago de resumen o
ajuste de sistema. Define desde dónde se edita y se elimina.
_Avoid_: fuente, tipo (el tipo es ingreso o gasto)

**Transacción manual**:
**Transacción** que el usuario carga en Transacciones. Lleva categoría y se edita desde ahí.
_Avoid_: transacción normal

**Transacción de una ocurrencia**:
**Transacción** que se crea al confirmar una **Ocurrencia**. Lleva categoría y se edita desde la
ocurrencia.
_Avoid_: transacción recurrente

**Transferencia**:
Paso de dinero entre dos cuentas propias. Genera dos **Transacciones**: un gasto en la cuenta de
origen y un ingreso en la de destino.
_Avoid_: movimiento entre cuentas

**Pago de resumen**:
**Transacción** con la que una cuenta paga un resumen de tarjeta de crédito. Es un gasto sin
categoría y se edita desde el resumen.
_Avoid_: pago de tarjeta

**Ajuste de sistema**:
**Transacción** que crea el sistema para llevar el saldo de una cuenta al valor que cargó el
usuario: el saldo inicial o una corrección. No se edita.
_Avoid_: ajuste manual

**Ingresos y gastos del mes**:
Suma de las **Transacciones** de una cuenta en un mes, de todos los **Orígenes** salvo los
**Ajustes de sistema**.
_Avoid_: balance mensual

## Reportes

**Período**:
Mes o año que se analiza en Reportes.
_Avoid_: rango

**Ahorro**:
Ingresos menos gastos de un **Período**, en una sola moneda. Puede ser negativo. Su porcentaje se
calcula sobre los ingresos.
_Avoid_: balance, ganancia

**Desglose**:
Reparto de los gastos o de los ingresos de un **Período** por categoría. Las **Transferencias** y los
**Pagos de resumen**, que no tienen categoría, se agrupan en "Transferencias" y "Tarjeta de crédito".
_Avoid_: resumen (es el de la tarjeta)

## Transacciones recurrentes

**Regla**:
Define un pago o cobro que se repite en el tiempo: plantilla, patrón de recurrencia, fin y
confirmación automática. El tipo (ingreso o gasto) sale de la categoría. Una frecuencia única
representa un pago de una sola vez.
_Avoid_: transacción recurrente, evento recurrente, serie, recurrencia

**Plantilla**:
Datos de la regla que se copian a cada ocurrencia: cuenta, categoría, descripción y monto planificado.

**Copia de la plantilla**:
Datos de la plantilla guardados en una ocurrencia en el momento en que se guarda. No cambian al
editar la regla y precargan el diálogo de confirmar.
_Avoid_: snapshot

**Patrón de recurrencia**:
Frecuencia, intervalo, días de la semana o del mes, "Comienza el" y fin. Define cuándo vence la regla.
_Avoid_: periodicidad

**Comienza el**:
Fecha desde la que corre la regla y desde la que se cuentan el "cada N" y el fin. No es un
vencimiento, salvo en las reglas diarias y anuales. En el pago único se llama "Fecha".
_Avoid_: fecha de inicio del primer vencimiento

**Primer vencimiento**:
Primera fecha que genera el patrón a partir de "Comienza el". Se calcula; no es un dato que se cargue.

**Días de la semana**:
Días elegidos para una regla semanal, de lunes a domingo. Siempre hay al menos uno.

**Días del mes**:
Días elegidos para una regla mensual, del 1 al 31. Si un día no existe en el mes se ajusta al último.
Siempre hay al menos uno.

**Fin de la regla**:
Límite opcional: hasta una fecha (incluida) o después de N veces (cuenta vencimientos, pagados u
omitidos). Si no se define, la regla no termina.

**Ocurrencia**:
Una fecha de vencimiento de una regla. Se guarda cuando vence o cuando se resuelve por adelantado.
_Avoid_: instancia, evento

**Vencimiento**:
Fecha de una ocurrencia. La identifica dentro de la regla.
_Avoid_: due date

**Programada**:
Ocurrencia futura que todavía no se guardó. Se calcula desde el patrón.
_Avoid_: pendiente, próxima

**Pendiente**:
Ocurrencia guardada cuya fecha llegó y que todavía no se confirmó ni se omitió.
_Avoid_: impaga

**Vencida**:
Etiqueta de una ocurrencia pendiente cuya fecha de vencimiento ya pasó. No es un estado aparte.
_Avoid_: impaga, atrasada

**Confirmada**:
Ocurrencia pagada o cobrada. Tiene una transacción asociada.
_Avoid_: pagada, realizada

**Omitida**:
Ocurrencia que no se pagó ni se cobró. No tiene transacción asociada.
_Avoid_: salteada, cancelada

**Resolver**:
Confirmar u omitir una ocurrencia, antes o después de su vencimiento.

**Confirmación**:
Acto de marcar una ocurrencia como pagada o cobrada y crear la transacción.

**Pago**:
Confirmación de un gasto.

**Cobro**:
Confirmación de un ingreso.

**Omisión**:
Acto de marcar una ocurrencia como no pagada ni cobrada, sin crear transacción.

**Deshacer**:
Volver atrás una ocurrencia resuelta. Queda pendiente si su fecha ya llegó, o programada si no.

**Confirmación automática**:
Propiedad de la regla que confirma la ocurrencia el día del vencimiento, sin intervención del
usuario, solo si ese día se procesa.
_Avoid_: pago automático, débito automático

**Confirmada por**:
Origen de una confirmación: manual o automática.

**Monto planificado**:
Monto previsto de la regla. No es un hecho hasta que se confirma.
_Avoid_: monto estimado, presupuesto

**Monto confirmado**:
Monto real de la transacción creada al confirmar. Puede diferir del planificado.

**Fecha de pago**:
Fecha en la que el pago o cobro impacta en la cuenta. No puede ser posterior a hoy; en la
confirmación automática es el vencimiento.
_Avoid_: fecha de confirmación

**Próxima ocurrencia**:
Lo de hoy sin resolver (la Pendiente de hoy) o, si no hay, la Programada más cercana desde hoy. Una Vencida nunca es la próxima ocurrencia: se cuenta aparte. Una regla que solo tiene Vencidas no tiene próxima ocurrencia. Una Cancelada tampoco, salvo la Pendiente de hoy si se canceló el día de un vencimiento: mañana pasa a ser una Vencida.
_Avoid_: próximo vencimiento

**Calendario**:
Secuencia completa de vencimientos de una regla, desde "Comienza el" hasta su fin o cancelación.

**Hueco**:
Fechas del patrón que nunca se generaron porque la regla no estaba activa o eran anteriores a hoy.

**Regla activa**:
Regla a la que le queda alguna ocurrencia programada o pendiente.

**Regla cancelada**:
Regla que el usuario canceló: deja de generar fechas posteriores a hoy y lo ya guardado sigue. Se
vuelve a activar editándola.
_Avoid_: eliminada, inactiva

**Regla finalizada**:
Regla a la que no le queda nada por resolver. Se deduce; no se guarda.
_Avoid_: inactiva

**Regla eliminada**:
Regla borrada por el usuario. Sus transacciones se conservan como **Transacciones manuales** o se
eliminan, según lo que elija.

**Zona horaria**:
Zona fija en la configuración que define "hoy" y cuándo corre el job. Los vencimientos no tienen hora.
