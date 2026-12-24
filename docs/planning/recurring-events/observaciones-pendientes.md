# Observaciones pendientes

Observaciones que salieron al implementar el ticket 04 (Confirmar una ocurrencia), en la rama `ticket-4`, el 14/12/2026. Se revisaron el 15/12/2026: cada punto dice al final dónde quedó. El punto 9 salió del ticket 05 (Omitir), en la rama `ticket-5`, el 15/12/2026, y el 10 del ticket 06 (Deshacer), en la rama `ticket-06`, el 16/12/2026.

Cada punto dice qué pasa, un ejemplo, dónde está, de dónde salió, las opciones, una recomendación, qué toca y su estado:

- **Decidido:** ya se resolvió qué hacer; falta planificarlo.
- **Mejora:** idea para pensar, sin decisión todavía.
- **Para discutir:** hay que hablarlo antes de decidir.

## 1. Las transacciones que no son manuales no aparecen en Transacciones ni en el dashboard

**Qué pasa.** La lista de Transacciones, los recientes del dashboard y la tarjeta de ingresos y gastos del mes muestran solo las transacciones manuales. Los saldos de las cuentas, en cambio, suman todas. Una transacción de otro origen cambia el saldo pero no se ve en ningún lado.

**Ejemplo.** Confirmás Netflix por $9.000. La cuenta baja $9.000, pero en Transacciones no hay ninguna fila "Netflix" y "Gastos del mes" no cambia. Lo mismo pasa hoy con las transferencias y los pagos de resumen de tarjeta.

**Dónde.**
- Solo manuales: `SmartPocket.Features/Transactions/List/TransactionListQueryHandler.cs`, `SmartPocket.Features/Dashboard/RecentTransactions/RecentTransactionsQueryHandler.cs` y `SmartPocket.Features/Dashboard/MonthlyBalances/MonthlyBalancesQueryHandler.cs` (`.Where(x => x.IsManualEntry)`).
- Todas: `SmartPocket.Features/Accounts/Get/AccountGetQueryHandler.cs` y `SmartPocket.Features/Dashboard/AccountBalances/AccountBalancesQueryHandler.cs`.

**De dónde salió.** El ticket 04 dice: "Se crea la transacción y los saldos, Transacciones y el dashboard se actualizan en el momento" (también la historia de usuario 56). En el ticket se resolvió primero incluyendo los pagos recurrentes en esas tres consultas, y después se volvió atrás: es un problema que viene de antes, en el código y en la spec, y no le corresponde a esta feature.

**Mejora.** Que el dashboard, Transacciones y las demás pantallas muestren todas las transacciones, de cualquier origen, y que cada una se trate según su origen. Por ejemplo, una recurrente no se abre en el editor de transacciones manuales.

**Toca.** Transactions, Dashboard y la pantalla de Transacciones. También las historias de usuario 55 y 56 de la spec de recurrentes.

**Estado.** Decidido: es una feature nueva, después de unir `recurringTransactions` a `main`. Transacciones y el dashboard muestran todas las transacciones, según los filtros, y cada origen se edita o elimina desde su propia feature. Está en la "Deuda conocida" de `docs/planning/roadmap.md`.

Hecho en `docs/planning/transacciones-todos-los-origenes/` (24/12/2026): las tres consultas usan la misma regla, todos los orígenes menos los ajustes de sistema, y las historias 55 y 56 se cumplen del todo.

## 2. Categoría y tipo (ingreso o gasto) excluyentes

**Qué pasa.** Una transacción guarda el tipo (`IsIncome`) y, a veces, una categoría, que también tiene su tipo. Los dos datos pueden contradecirse.

**Ejemplo.** Una transacción manual con la categoría "Sueldo" (ingreso) podría guardarse con `IsIncome = false`.

**Dónde.** `SmartPocket.Domain/Transactions/Transaction.cs` (`IsIncome` y `CategoryId`) y `Category.cs` (`IsIncome`).

**Mejora.** Si la transacción tiene categoría, el tipo sale de la categoría y no se guarda aparte. Si no tiene categoría (transferencias, ajustes, pagos de tarjeta), se guarda el tipo.

**Toca.** El modelo de la transacción, los casos de uso que la crean y la editan, y una migración.

**Estado.** Decidido: después de unir recurrentes a `main`, en la "Deuda conocida" del roadmap. Antes hay que decidir qué pasa cuando una categoría cambia de tipo: hoy se puede cambiar sin revisar sus transacciones, y si el tipo saliera de la categoría, se daría vuelta el signo de las transacciones pasadas. Lo mismo para las transacciones de una cuenta o una categoría eliminada.

Resuelto de otra forma (22/12/2026): el tipo no sale de la categoría. `IsIncome` se sigue guardando y se valida que coincida con el de la categoría, y el tipo de una categoría en uso no se cambia. Ver "Categoría que cambia de tipo" y "El tipo sale de la categoría" en la "Deuda conocida" del roadmap.

## 3. Renombrar los casos de uso de Transactions a "manual"

**Qué pasa.** Editar y eliminar de Transactions son solo para las transacciones manuales: rechazan cualquier otro origen. Las recurrentes tienen sus propios casos de uso en Recurrentes (editar el pago en el ticket 08, omitir y deshacer en los tickets 05 y 06). El nombre actual no lo dice.

**Dónde.** `SmartPocket.Features/Transactions/Update/TransactionUpdateCommandHandler.cs` y `SmartPocket.Features/Transactions/Delete/TransactionDeleteCommandHandler.cs`, y los que también son solo de manuales (crear, listar, recientes).

**Mejora.** Renombrarlos, por ejemplo a `ManualTransactionUpdateCommandHandler`, `ManualTransactionDeleteCommandHandler`, etc.

**Toca.** Transactions y sus tests. No cambia el comportamiento.

**Estado.** Hecho en el ticket 01 de `docs/planning/transacciones-todos-los-origenes/` (21/12/2026). Crear, editar, eliminar y obtener por id pasan a `Manual*` en el backend y en el frontend. Listar se queda en Transactions como `TransactionListQueryHandler`. Recientes pasa a Dashboard (`RecentTransactionsQueryHandler`, `GET /dashboard/recenttransactions`), con su caché bajo la clave `dashboard`.

## 4. Pagos conservados al eliminar una regla

**Qué pasa.** La spec dice, en "Acciones sobre la regla" → "Eliminar" (H27): "Conservar las transacciones: quedan sin ocurrencia viva y pasan a editarse desde Transacciones. Conservan el origen 'transacción recurrente' como dato." Pero editar y eliminar de Transactions rechazan todo lo que no es manual (punto 3). Si los pagos conservan el origen recurrente, quedan bloqueados para siempre: la regla ya no existe y Transacciones no los acepta. Además, por el punto 1, ni se verían.

**Ejemplo.** Eliminás la regla "Netflix" y elegís conservar sus 6 pagos. Esos pagos siguen diciendo "transacción recurrente" y no se pueden editar ni eliminar desde ningún lado.

**Opciones.**
- Al conservarlos, pasan a origen manual, porque así lo eligió el usuario y la regla ya no existe. Desde ahí se editan con los casos de uso de Transactions.
- Mantienen el origen recurrente y se agrega otra forma de editarlos.

**Recomendación.** Que pasen a manuales y ajustar esa línea de la spec.

**Toca.** Ticket 13 (Eliminar una regla) y la línea citada de la spec.

**Estado.** Decidido: pasan a origen manual. La ocurrencia eliminada conserva su `TransactionId`, que registra de dónde vino el pago. Se ajustaron la spec (H27) y el ticket 13.

## 5. Uso de extensiones

**Qué pasa.** En el ticket 04 se agregó y después se quitó una extensión de consulta (`WhereIncomeOrExpense`). Abrió una duda de criterio. El proyecto ya usa extensiones: paginación (`PagedQueryableExtensions`), validaciones (`CommonValidators`, `ValidationExtensions`), respuestas de la API (`ActionResultExtensions`) y mapeos de EF (`MapPropertyExtensions`).

**La duda.** ¿Una extensión que hace un `query.Where(...)` obliga a simular algo en los tests?

**Lo que se aclaró.** No: una extensión sobre `IQueryable` es una función pura. En los tests unitarios corre sobre los datos de `QueryableMocker` y en los de integración, sobre SQLite. Se preparan los datos, no la extensión, igual que si el `Where` estuviera en el handler. Los costos reales son otros:
- esconde una regla de negocio: quien lee el handler o arma el test no ve el filtro;
- si usa el reloj, un servicio estático, guarda o llama por HTTP, esconde una dependencia que no se puede reemplazar en un test;
- si EF no la puede traducir a SQL, los tests unitarios pasan y falla con la base real.

**Estado.** Decidido: es una sugerencia de criterio, no una regla. Está en la skill `backend-features` ("Métodos de extensión"), con una línea en `backend-data-access`. No se revisan las extensiones que ya existen.

## 6. Confirmar por adelantado y el fin "Después de N veces" al editar el patrón

**Qué pasa.** Para confirmar por adelantado, el sistema revisa si la fecha es una Programada de la regla. Esa revisión mira solo el calendario y no tiene en cuenta las ocurrencias ya guardadas. Hoy no falla, porque todavía no se puede editar la regla y todo lo guardado cae en su calendario.

**Ejemplo.** Alquiler el día 10, con fin "Después de 12 veces". Se edita el patrón al día 15 y quedan guardadas algunas del día 10. Las guardadas también ocupan su lugar y cuentan para el fin (C9), pero la revisión no las ve: podría aceptar que se confirme una fecha que ya está más allá del fin.

**Dónde.** `SmartPocket.Domain/RecurringTransactions/RecurringTransaction.cs`, método `IsScheduled`, que arma la línea de tiempo sin ocurrencias guardadas (`[]`). Lo usa `SmartPocket.Features/RecurringTransactions/ConfirmOccurrence/OccurrenceConfirmCommandHandler.cs`.

**Opciones.** Pasarle las ocurrencias guardadas de la regla a la revisión, o revisar cómo la línea de tiempo cuenta las guardadas para el fin cuando cambia el patrón.

**Toca.** Ticket 11 (Editar una regla) y, por la misma revisión, omitir por adelantado (ticket 05).

**Estado.** Decidido: se resuelve en el ticket 11. Con "Después de N veces", las guardadas desde "Comienza el" cuentan para las N, también fuera del calendario nuevo; las anteriores a "Comienza el" no. `IsScheduled` tiene que mirar las guardadas, y la vista previa al editar muestra dónde termina la regla. El caso que falla hoy: día 10, 12 veces desde el 09/01, hoy 13/03 con 3 guardadas; se cambia al día 15 sin tocar "Comienza el" y la línea de tiempo da 13 en lugar de 12. Si se mueve "Comienza el" a hoy, son 12 desde hoy (3 + 12 = 15), y eso es correcto.

Hecho en el ticket 11 (17/12/2026): quedan como mucho N − S Programadas, desde hoy y sin pasar de la fecha N del calendario (`RecurrenceTimeline.DueDates`), `IsScheduled` y el job miran todas las guardadas de la regla, y Próximos, Reglas y el detalle las traen cuando la regla tiene fin por cantidad.

## 7. Categoría planificada eliminada: no se controla el tipo

**Qué pasa.** Al confirmar, se controla que la categoría elegida sea del mismo tipo que la de la copia (H26). Si la categoría de la copia fue eliminada, el sistema no puede saber de qué tipo era y deja pasar cualquiera.

**Ejemplo.** La regla "Alquiler" usaba la categoría de gasto "Vivienda" y se elimina "Vivienda". Al confirmar una Vencida se podría elegir "Sueldo" (ingreso), y el alquiler quedaría registrado como un cobro.

**Dónde.** `SmartPocket.Features/RecurringTransactions/ConfirmOccurrence/OccurrenceConfirmCommandHandler.cs`: busca el tipo de las dos categorías y, si la de la copia no aparece (las eliminadas quedan fuera de las consultas), no controla.

**Opciones.** Buscar el tipo de la categoría eliminada igual (sin el filtro de eliminadas); guardar el tipo en la copia de la ocurrencia; o tomar el tipo de la regla.

**Toca.** Ticket 14 (Cuenta o categoría eliminada) y C14.

**Estado.** Resuelto (21/12/2026): ya no puede pasar, porque una categoría en uso, también por la copia de una ocurrencia, no se puede eliminar. El ticket 14 se reemplazó por esa regla. La categoría que cambia de tipo se resolvió el 22/12/2026: el tipo de una categoría en uso no se cambia.

## 8. Partes repetidas entre el diálogo de la regla y el de confirmar

**Qué pasa.** El diálogo de confirmar tiene partes copiadas casi iguales del diálogo de crear una regla: el selector de cuenta con su ícono, el selector de categoría, el aviso de cambio de moneda y el estilo de las etiquetas de los campos. Si cambia cómo se ve una de esas partes, hay que cambiarla en los dos lugares.

**Dónde.** `webapp/src/features/recurring-transactions/OccurrenceConfirmModal.tsx` y `RecurringTransactionFormModal.tsx`. El estilo de las etiquetas (`LABEL_CLASS`) también está en `RecurrencePatternFields.tsx`.

**Mejora.** Hacer esas piezas una sola vez y usarlas en los dos diálogos. El diálogo de editar el pago (ticket 08) usaría las mismas.

**Toca.** La feature de recurrentes del frontend. No cambia el comportamiento.

**Estado.** Hecho en el ticket 08 (16/12/2026): `AccountSelect`, `CategorySelect`, `CurrencyChangeWarning` y `formStyles.ts` (`LABEL_CLASS`), usados por los dos diálogos y los campos del patrón.

## 9. El aviso de omitir puede no coincidir con lo que pasa

**Qué pasa.** El aviso previo a omitir sale del estado que muestra la pantalla. El servidor omite la ocurrencia sin revisar si el estado cambió desde que se cargó la lista. Si la confirmación automática la paga en ese rato, el aviso dice "No se creará ninguna transacción." y el servidor igual borra el pago. El resultado es el que quería el usuario (queda sin pagar), pero no se lo avisó.

**Ejemplo.** Abrís Próximos a las 00:05 y Netflix vence hoy, con confirmación automática: se ve como Programada. A las 00:10 el sistema la confirma y crea el pago. A las 00:12 tocás "Omitir": el aviso no menciona el pago, y al aceptar el pago se borra.

**Dónde.** `SmartPocket.Features/RecurringTransactions/SkipOccurrence/OccurrenceSkipCommandHandler.cs` y `webapp/src/features/recurring-transactions/UpcomingTab.tsx`.

**De dónde salió.** La revisión del ticket 05, contra "Nada se omite ni se confirma tarde sin que el usuario lo vea." de la spec. Desde el ticket 07 (16/12/2026), que agregó la confirmación automática, ya puede pasar. La pantalla ya actualiza siempre los saldos y Transacciones después de omitir.

**Opciones.** Que la pantalla mande el estado que vio y el servidor rechace la omisión si cambió; o dejarlo así, porque es un caso muy raro y el resultado es el esperado.

**Toca.** Omitir, en el backend y en Próximos.

**Estado.** Para discutir: es un caso raro, no bloquea la entrega. Se evalúa después de unir `recurringTransactions` a `main`.

## 10. Deshacer algo resuelto por adelantado que la regla ya no tiene

**Qué pasa.** Lo resuelto por adelantado se conserva aunque después la regla se cancele, termine antes o cambie de patrón (C10). Si se deshace, desaparece, con el aviso "Esta fecha ya no está en la regla; al deshacer, desaparece." Si era un pago, se borra. No hay otra salida: no puede quedar Pendiente, porque su fecha todavía no llegó, ni Programada, porque la regla ya no tiene esa fecha.

**Ejemplo.** "Internet", todos los meses el 16. El 16/12 se paga el de diciembre y, ese día o unos días después, también el del 16/01 por adelantado. Después se cancela la regla o se la hace terminar el 31/12. El pago del 16/01 sigue en su fecha. Si se deshace, el 16/01 desaparece y se borra el pago.

**Dónde.** `SmartPocket.Features/RecurringTransactions/UndoOccurrence/OccurrenceUndoCommandHandler.cs`, el campo `DisappearsOnUndo` de Próximos y `getUndoConfirmationText` en `webapp/src/features/recurring-transactions/occurrenceStatus.ts`.

**De dónde salió.** La implementación del ticket 06. Se revisó con el usuario el 16/12/2026: lo hecho está bien, y el aviso alcanza.

**Opciones, además del aviso.**
- Preguntar si se quiere conservar la transacción: en ese caso, pasa a ser manual, como al eliminar una regla conservando los pagos (H27).
- Marcar esas ocurrencias como una excepción (por ejemplo, un `IsException`): una fecha que debe seguir valiendo aunque la regla ya terminó o se canceló.

**Toca.** Deshacer, en el backend y en Próximos.

**Estado.** Mejora: solo para tener en cuenta. No cambia lo hecho en el ticket 06.

## Dónde quedó cada punto

- En los tickets de recurrentes: el 8 (ticket 08), el 6 (ticket 11), el 4 (ticket 13) y el 7 en lo mínimo (ticket 14).
- En las skills del backend: el 5.
- Después de unir recurrentes a `main`, en la "Deuda conocida" de `docs/planning/roadmap.md`: el 1 y el 3 (una feature nueva), el 2 y el resto del 7. Ya se resolvieron todos (ver cada punto).
- Para evaluar después de unir recurrentes a `main`: el 9.
- Solo para tener en cuenta: el 10.
