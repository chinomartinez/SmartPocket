# Observaciones pendientes

Observaciones que salieron al implementar el ticket 04 (Confirmar una ocurrencia), en la rama `ticket-4`, el 14/12/2026. Son para planificar en otra sesión: este documento no cambia la spec ni los tickets.

Cada punto dice qué pasa, un ejemplo, dónde está, de dónde salió, las opciones, una recomendación, qué toca y su estado:

- **Decidido:** ya se resolvió qué hacer; falta planificarlo.
- **Mejora:** idea para pensar, sin decisión todavía.
- **Para discutir:** hay que hablarlo antes de decidir.

## 1. Las transacciones que no son manuales no aparecen en Transacciones ni en el dashboard

**Qué pasa.** La lista de Transacciones, los recientes del dashboard y la tarjeta de ingresos y gastos del mes muestran solo las transacciones manuales. Los saldos de las cuentas, en cambio, suman todas. Una transacción de otro origen cambia el saldo pero no se ve en ningún lado.

**Ejemplo.** Confirmás Netflix por $9.000. La cuenta baja $9.000, pero en Transacciones no hay ninguna fila "Netflix" y "Gastos del mes" no cambia. Lo mismo pasa hoy con las transferencias y los pagos de resumen de tarjeta.

**Dónde.**
- Solo manuales: `SmartPocket.Features/Transactions/List/TransactaionListQueryHandler.cs`, `SmartPocket.Features/Transactions/GetRecents/TransactionGetRecentsQueryHandler.cs` y `SmartPocket.Features/Dashboard/MonthlyBalances/MonthlyBalancesQueryHandler.cs` (`.Where(x => x.IsManualEntry)`).
- Todas: `SmartPocket.Features/Accounts/Get/AccountGetQueryHandler.cs` y `SmartPocket.Features/Dashboard/AccountBalances/AccountBalancesQueryHandler.cs`.

**De dónde salió.** El ticket 04 dice: "Se crea la transacción y los saldos, Transacciones y el dashboard se actualizan en el momento" (también la historia de usuario 56). En el ticket se resolvió primero incluyendo los pagos recurrentes en esas tres consultas, y después se volvió atrás: es un problema que viene de antes, en el código y en la spec, y no le corresponde a esta feature.

**Mejora.** Que el dashboard, Transacciones y las demás pantallas muestren todas las transacciones, de cualquier origen, y que cada una se trate según su origen. Por ejemplo, una recurrente no se abre en el editor de transacciones manuales.

**Toca.** Transactions, Dashboard y la pantalla de Transacciones. También las historias de usuario 55 y 56 de la spec de recurrentes.

**Estado.** Decidido que queda fuera del ticket 04. La mejora está para pensar.

## 2. Categoría y tipo (ingreso o gasto) excluyentes

**Qué pasa.** Una transacción guarda el tipo (`IsIncome`) y, a veces, una categoría, que también tiene su tipo. Los dos datos pueden contradecirse.

**Ejemplo.** Una transacción manual con la categoría "Sueldo" (ingreso) podría guardarse con `IsIncome = false`.

**Dónde.** `SmartPocket.Domain/Transactions/Transaction.cs` (`IsIncome` y `CategoryId`) y `Category.cs` (`IsIncome`).

**Mejora.** Si la transacción tiene categoría, el tipo sale de la categoría y no se guarda aparte. Si no tiene categoría (transferencias, ajustes, pagos de tarjeta), se guarda el tipo.

**Toca.** El modelo de la transacción, los casos de uso que la crean y la editan, y una migración.

**Estado.** Mejora.

## 3. Renombrar los casos de uso de Transactions a "manual"

**Qué pasa.** Editar y eliminar de Transactions son solo para las transacciones manuales: rechazan cualquier otro origen. Las recurrentes tienen sus propios casos de uso en Recurrentes (editar el pago en el ticket 08, omitir y deshacer en los tickets 05 y 06). El nombre actual no lo dice.

**Dónde.** `SmartPocket.Features/Transactions/Update/TransactionUpdateCommandHandler.cs` y `SmartPocket.Features/Transactions/Delete/TransactionDeleteCommandHandler.cs`, y los que también son solo de manuales (crear, listar, recientes).

**Mejora.** Renombrarlos, por ejemplo a `ManualTransactionUpdateCommandHandler`, `ManualTransactionDeleteCommandHandler`, etc.

**Toca.** Transactions y sus tests. No cambia el comportamiento.

**Estado.** Mejora.

## 4. Pagos conservados al eliminar una regla

**Qué pasa.** La spec dice, en "Acciones sobre la regla" → "Eliminar" (H27): "Conservar las transacciones: quedan sin ocurrencia viva y pasan a editarse desde Transacciones. Conservan el origen 'transacción recurrente' como dato." Pero editar y eliminar de Transactions rechazan todo lo que no es manual (punto 3). Si los pagos conservan el origen recurrente, quedan bloqueados para siempre: la regla ya no existe y Transacciones no los acepta. Además, por el punto 1, ni se verían.

**Ejemplo.** Eliminás la regla "Netflix" y elegís conservar sus 6 pagos. Esos pagos siguen diciendo "transacción recurrente" y no se pueden editar ni eliminar desde ningún lado.

**Opciones.**
- Al conservarlos, pasan a origen manual, porque así lo eligió el usuario y la regla ya no existe. Desde ahí se editan con los casos de uso de Transactions.
- Mantienen el origen recurrente y se agrega otra forma de editarlos.

**Recomendación.** Que pasen a manuales y ajustar esa línea de la spec.

**Toca.** Ticket 13 (Eliminar una regla) y la línea citada de la spec.

**Estado.** Decidido que pasarían a manuales; hay que evaluarlo mejor al planificar el ticket 13.

## 5. Uso de extensiones

**Qué pasa.** En el ticket 04 se agregó y después se quitó una extensión de consulta (`WhereIncomeOrExpense`). Abrió una duda de criterio. El proyecto ya usa extensiones: paginación (`PagedQueryableExtensions`), validaciones (`CommonValidators`, `ValidationExtensions`), respuestas de la API (`ActionResultExtensions`) y mapeos de EF (`MapPropertyExtensions`).

**Criterio del usuario.** Suelen ser una mala práctica cuando esconden una operación que devuelve un resultado (una consulta, una acción), porque ocultan lo que pasa y obligan a simularlas o a preparar datos en los tests, incluso en los de integración. Pueden convenir para cosas internas, como cálculos.

**Opciones.** Dejarlo como criterio de revisión; sumarlo a las guías del backend; o revisar las extensiones existentes con ese criterio.

**Toca.** Las guías del backend (`.claude/skills/backend-*`) si se decide sumarlo.

**Estado.** Para discutir.

## 6. Confirmar por adelantado y el fin "Después de N veces" al editar el patrón

**Qué pasa.** Para confirmar por adelantado, el sistema revisa si la fecha es una Programada de la regla. Esa revisión mira solo el calendario y no tiene en cuenta las ocurrencias ya guardadas. Hoy no falla, porque todavía no se puede editar la regla y todo lo guardado cae en su calendario.

**Ejemplo.** Alquiler el día 10, con fin "Después de 12 veces". Se edita el patrón al día 15 y quedan guardadas algunas del día 10. Las guardadas también ocupan su lugar y cuentan para el fin (C9), pero la revisión no las ve: podría aceptar que se confirme una fecha que ya está más allá del fin.

**Dónde.** `SmartPocket.Domain/RecurringTransactions/RecurringTransaction.cs`, método `IsScheduled`, que arma la línea de tiempo sin ocurrencias guardadas (`[]`). Lo usa `SmartPocket.Features/RecurringTransactions/ConfirmOccurrence/OccurrenceConfirmCommandHandler.cs`.

**Opciones.** Pasarle las ocurrencias guardadas de la regla a la revisión, o revisar cómo la línea de tiempo cuenta las guardadas para el fin cuando cambia el patrón.

**Toca.** Ticket 11 (Editar una regla) y, por la misma revisión, omitir por adelantado (ticket 05).

**Estado.** Para discutir.

## 7. Categoría planificada eliminada: no se controla el tipo

**Qué pasa.** Al confirmar, se controla que la categoría elegida sea del mismo tipo que la de la copia (H26). Si la categoría de la copia fue eliminada, el sistema no puede saber de qué tipo era y deja pasar cualquiera.

**Ejemplo.** La regla "Alquiler" usaba la categoría de gasto "Vivienda" y se elimina "Vivienda". Al confirmar una Vencida se podría elegir "Sueldo" (ingreso), y el alquiler quedaría registrado como un cobro.

**Dónde.** `SmartPocket.Features/RecurringTransactions/ConfirmOccurrence/OccurrenceConfirmCommandHandler.cs`: busca el tipo de las dos categorías y, si la de la copia no aparece (las eliminadas quedan fuera de las consultas), no controla.

**Opciones.** Buscar el tipo de la categoría eliminada igual (sin el filtro de eliminadas); guardar el tipo en la copia de la ocurrencia; o tomar el tipo de la regla.

**Toca.** Ticket 14 (Cuenta o categoría eliminada) y C14.

**Estado.** Para discutir.

## 8. Partes repetidas entre el diálogo de la regla y el de confirmar

**Qué pasa.** El diálogo de confirmar tiene partes copiadas casi iguales del diálogo de crear una regla: el selector de cuenta con su ícono, el selector de categoría, el aviso de cambio de moneda y el estilo de las etiquetas de los campos. Si cambia cómo se ve una de esas partes, hay que cambiarla en los dos lugares.

**Dónde.** `webapp/src/features/recurring-transactions/OccurrenceConfirmModal.tsx` y `RecurringTransactionFormModal.tsx`. El estilo de las etiquetas (`LABEL_CLASS`) también está en `RecurrencePatternFields.tsx`.

**Mejora.** Hacer esas piezas una sola vez y usarlas en los dos diálogos. El diálogo de editar el pago (ticket 08) usaría las mismas.

**Toca.** La feature de recurrentes del frontend. No cambia el comportamiento.

**Estado.** Mejora.

## Orden sugerido

1. Los que afectan tickets próximos, en el orden de los tickets: 6 (ticket 11), 4 (ticket 13) y 7 (ticket 14).
2. El 8, antes del ticket 08, que vuelve a usar el mismo diálogo.
3. Las mejoras generales: 1, 2 y 3. El 1 conviene antes del 4, porque decide cómo se ven los pagos conservados.
4. El 5, cuando se revisen las guías del backend.
