# Transacciones de todos los orígenes

Type: enhancement
Status: ready-for-agent

> Sale de la "Deuda conocida" de `docs/planning/roadmap.md` y de los puntos 1 y 3 de `docs/planning/recurring-events/observaciones-pendientes.md`. Cumple del todo las historias 55 y 56 de `docs/planning/recurring-events/spec.md`. Vocabulario: `GLOSSARY.md` (sección "Transacciones").

## Problem Statement

El saldo de una cuenta suma todas sus transacciones, pero Transacciones, los recientes del dashboard y la tarjeta de ingresos y gastos del mes muestran solo las **transacciones manuales**. Una **transacción de una ocurrencia**, una **transferencia** o un **pago de resumen** cambian el saldo y no aparecen en ningún lado.

Por ejemplo: confirmás Netflix por $9.000. La cuenta baja $9.000, pero en Transacciones no hay ninguna fila "Netflix" y "Gastos del mes" no cambia. Lo mismo pasa al transferir $600.000 de la Caja de ahorro al broker o al pagar el resumen de la tarjeta. El usuario no puede explicar por qué cambió su saldo.

## Solution

Transacciones, los recientes del dashboard y los **ingresos y gastos del mes** muestran las transacciones de todos los orígenes de la cuenta elegida, salvo los **ajustes de sistema**. Las tres pantallas usan la misma regla, así que lo que se lista es lo que se suma: el total de Transacciones para un mes coincide con la tarjeta del dashboard.

Cada fila se ve según su **origen**: ícono, color y título propios cuando no hay categoría. Cada origen se edita y se elimina desde su feature dueña:

- la transacción manual, desde Transacciones, como hoy;
- la transacción de una ocurrencia, desde la ocurrencia, en el detalle de la regla;
- la transferencia, desde Transferencias;
- el pago de resumen, desde el resumen de la tarjeta.

Al tocar una fila que no es manual, la app navega a la página dueña y abre ahí el diálogo de esa transacción.

## User Stories

### Ver todos los orígenes

1. Como usuario, quiero ver en Transacciones las transacciones de una ocurrencia confirmada, para encontrar el pago de Netflix junto a mis otros gastos.
2. Como usuario, quiero ver en Transacciones las transferencias de la cuenta elegida, para saber por qué bajó o subió su saldo.
3. Como usuario, quiero que una transferencia aparezca como gasto en la cuenta de origen y como ingreso en la de destino, porque es plata que salió de una cuenta y entró en la otra.
4. Como usuario, quiero ver en Transacciones los pagos de resumen hechos desde la cuenta elegida, para ver cuándo pagué la tarjeta.
5. Como usuario, quiero que los ajustes de sistema (saldo inicial y correcciones de saldo) no aparezcan en Transacciones, porque no son ingresos ni gastos; se ven en el saldo.
6. Como usuario, quiero ver en los recientes del dashboard las últimas transacciones de la cuenta elegida, de cualquier origen salvo los ajustes, para tener el panorama al abrir la app.
7. Como usuario, quiero que los ingresos y gastos del mes del dashboard incluyan las transacciones de ocurrencias, las transferencias y los pagos de resumen de la cuenta elegida, para que reflejen la plata que entró y salió de esa cuenta.
8. Como usuario, quiero que los ingresos y gastos del mes no incluyan los ajustes de sistema, para que crear una cuenta con saldo no cuente como un ingreso que no cobré.
9. Como usuario, quiero que la variación contra el mes anterior use la misma regla, para comparar lo mismo con lo mismo.
10. Como usuario, quiero que el total de Transacciones sea la suma de lo que veo en la lista, para no tener que adivinar qué cuenta y qué no.
11. Como usuario, quiero que el total de Transacciones para un mes coincida con la tarjeta del dashboard para ese mes y esa cuenta, para no ver dos números distintos para lo mismo.

### Cómo se ve cada origen

12. Como usuario, quiero que una transacción manual se vea como hoy, con el ícono y el color de su categoría, para no perder lo que ya conozco.
13. Como usuario, quiero que una transacción de una ocurrencia se vea con el ícono de su categoría y una marca de recurrente, para saber que viene de una regla.
14. Como usuario, quiero que una transferencia se vea con un ícono y un color de transferencia y un título con la otra cuenta ("A Broker", "Desde Caja de ahorro"), para entender de un vistazo a dónde fue la plata.
15. Como usuario, quiero que un pago de resumen se vea con un ícono de tarjeta y un título con la tarjeta y el resumen, para saber qué pagué aunque no tenga descripción.
16. Como usuario, quiero que la fila de una transacción sin categoría no muestre una categoría vacía ni rota, para que la lista se vea prolija.
17. Como usuario, quiero ver lo mismo en Transacciones y en los recientes del dashboard, para reconocer cada origen en las dos pantallas.

### Editar desde la feature dueña

18. Como usuario, quiero que tocar una transacción manual abra su diálogo de edición en la misma pantalla, como hoy.
19. Como usuario, quiero que tocar una transacción de una ocurrencia me lleve al detalle de su regla con el diálogo de editar el pago abierto, para corregirla sin que se desincronice de la ocurrencia (H54 y H55 de recurrentes).
20. Como usuario, quiero que tocar una transferencia me lleve a Transferencias con esa transferencia abierta, para editarla o eliminarla con sus dos lados.
21. Como usuario, quiero que tocar un pago de resumen me lleve a la tarjeta con los pagos de ese resumen abiertos, para editarlo desde el resumen.
22. Como usuario, quiero que la página dueña abra la transacción aunque no entre en sus filtros actuales (por ejemplo, una transferencia de otro mes), para no tener que buscarla.
23. Como usuario, quiero que, al cerrar el diálogo que se abrió desde un link, volver atrás me lleve a donde estaba y no reabra el diálogo, para navegar sin sorpresas.
24. Como usuario, quiero poder compartir o recargar la URL con el diálogo abierto y que se abra igual, para no perder lo que estaba mirando.
25. Como usuario, quiero que desde Transacciones no se puedan editar ni eliminar las transacciones que no son manuales, para que no se desincronicen de su dueña (H55 de recurrentes).
26. Como usuario, quiero que el backend rechace editar o eliminar desde Transacciones una transacción que no es manual, aunque la pantalla no lo ofrezca, como hoy.

### Datos al día

27. Como usuario, quiero que confirmar, editar, omitir o deshacer una ocurrencia actualice Transacciones y el dashboard en el momento (H56 de recurrentes).
28. Como usuario, quiero que crear, editar o eliminar una transferencia actualice Transacciones y el dashboard en el momento.
29. Como usuario, quiero que crear, editar o eliminar un pago de resumen actualice Transacciones y el dashboard en el momento.
30. Como usuario, quiero que eliminar una regla conservando sus pagos los muestre en Transacciones como manuales, editables desde ahí (H27 de recurrentes).

### Filtros

31. Como usuario, quiero que el filtro de cuenta, el de ingreso o gasto y el de período de Transacciones sigan funcionando igual, con todos los orígenes.
32. Como usuario, quiero que la búsqueda encuentre las transacciones por su descripción, de cualquier origen, como hoy.

## Implementation Decisions

### Regla de qué se muestra y qué se suma

- Las tres consultas (lista de Transacciones, recientes y los ingresos y gastos del mes) toman todas las transacciones de la cuenta menos los ajustes de sistema. Es la misma regla en las tres; no hay otra excepción por origen.
- El total de Transacciones es la suma de las filas que devuelve la lista para el tipo elegido. No se excluye nada del total que esté en la lista.
- Una transferencia cuenta como gasto en la cuenta de origen y como ingreso en la de destino, según el tipo de cada una de sus dos transacciones. El dashboard siempre muestra una cuenta.
- Un pago de resumen cuenta como gasto de la cuenta que paga.
- El ahorro del mes sigue siendo ingresos menos gastos, con la misma regla.

### Renombres a `Manual*` (punto 3 de las observaciones)

- Crear, editar, eliminar y obtener por id de Transactions pasan a llamarse `Manual*` (handlers, commands, requests, DTOs y validators). No cambia su comportamiento: editar y eliminar siguen rechazando lo que no es manual.
- Listar se queda en Transactions con su nombre, porque deja de ser solo de manuales. Se corrige el error de tipeo del nombre de su handler.
- Recientes se mueve a la feature Dashboard del backend, con su endpoint en el controller del dashboard. Se corrige el error de tipeo del nombre de su request. El hook del frontend pasa al servicio del dashboard.
- Los endpoints de las transacciones manuales mantienen sus rutas, para no romper el frontend sin necesidad.

### Fila compartida

- La lista y los recientes devuelven la misma fila y comparten su proyección, para no mantenerla dos veces.
- La fila lleva el origen, la categoría nullable (solo la tienen las manuales y las de una ocurrencia) y los datos del dueño que hacen falta para el título y para navegar:
  - transacción de una ocurrencia: el id de la regla y el vencimiento de la ocurrencia;
  - transferencia: el id de la transferencia y la otra cuenta (id, nombre e ícono);
  - pago de resumen: el id de la tarjeta, el id del resumen, el nombre de la tarjeta y la descripción del resumen;
  - manual: sin dueño.
- Una transacción no apunta a su dueño: la relación está del lado del dueño (la ocurrencia, la transferencia y el pago de resumen guardan el id de la transacción). La consulta resuelve el dueño con joins o subconsultas a esas tablas.
- Una ocurrencia eliminada conserva el id de su transacción, pero esa transacción ya es manual (H27). El dueño de una transacción de una ocurrencia se busca solo entre ocurrencias no eliminadas; los filtros globales de EF ya lo hacen.
- El contrato de la fila es una forma discriminada por origen: cada origen trae solo los datos de su dueño. Los nombres exactos se definen al implementar.

### Frontend

- La fila de transacción (ícono, color y título según el origen) va en los componentes compartidos, porque la usan Transacciones y los recientes del dashboard, y una feature no importa otra. El armado del título y del ícono es una función pura, separada del componente.
- Una transferencia y un pago de resumen usan un ícono y un color fijos por origen, con los colores semánticos que ya existen (el de transferencia, entre ellos). La transacción de una ocurrencia usa el ícono de su categoría y una marca de recurrente.
- La función que decide a dónde ir desde una fila va en `router/`, junto a las rutas: recibe la fila y devuelve la ruta de la página dueña con su parámetro, o nada para la manual, que abre su diálogo en la misma pantalla.
- Cada página dueña abre su diálogo a partir de un parámetro en la URL:
  - Transferencias, con el id de la transferencia: abre el diálogo de la transferencia, que la carga por id;
  - Tarjetas, con la tarjeta y el resumen: elige la tarjeta y abre los pagos de ese resumen;
  - detalle de la regla, con el vencimiento: abre el diálogo de editar el pago de esa ocurrencia.
- El diálogo se abre aunque la transacción no entre en los filtros actuales de la página. Al cerrarlo, la página quita el parámetro reemplazando la entrada del historial, para que volver atrás no lo reabra.
- Transacciones oculta editar y eliminar para lo que no es manual; tocar la fila navega a la página dueña.

### Invalidación de caché

- Las mutaciones de transferencias (crear, editar y eliminar), de pagos de resumen (crear, editar y eliminar) y la edición del saldo de una cuenta invalidan también `transactions`, además de lo que ya invalidan (`accounts` y `dashboard`).
- Las mutaciones de recurrentes ya invalidan `transactions`, `accounts` y `dashboard`.
- Los recientes pasan a la clave `dashboard`, junto con la tarjeta del mes, al moverse al servicio del dashboard.

## Testing Decisions

- Un buen test comprueba lo que devuelve la consulta o la función a partir de sus datos de entrada, no cómo lo calcula. Los tests de integración preparan datos reales en la base y miran el resultado; no simulan la regla de qué se muestra.
- **Backend: los handlers de las tres consultas**, con tests de integración sobre SQLite en memoria (`IntegrationTestFixture`). Antecedente: `UpcomingRulesQueryHandlerIntegrationTests`.
  - Un mismo escenario para las tres: una cuenta con una transacción manual, una de una ocurrencia confirmada, una transferencia (las dos cuentas), un pago de resumen y un ajuste de sistema.
  - La lista y los recientes devuelven todas menos el ajuste, cada una con su origen y los datos de su dueño.
  - La transferencia aparece como gasto en la cuenta de origen y como ingreso en la de destino.
  - Los ingresos y gastos del mes suman todos los orígenes menos el ajuste, también en el mes anterior.
  - El total de la lista para un tipo y un mes coincide con la tarjeta del mes.
  - Una transacción de una regla eliminada que se conservó aparece como manual, sin dueño.
  - La regla "todos menos los ajustes" se prueba a través de los handlers, sin un punto de prueba propio.
- **Backend: los renombres** no llevan tests nuevos. Se renombran los tests de integración que ya existen de editar y eliminar, que siguen comprobando que se rechaza lo que no es manual.
- **Frontend: funciones puras con Vitest** en entorno node. Antecedentes: `upcomingRuleRow.test.ts` y `occurrenceBadges.test.ts`.
  - La función de `router/` que decide a dónde ir: una ruta con su parámetro por cada origen y nada para la manual.
  - La función que arma el título y el ícono según el origen: "A Broker" o "Desde Caja de ahorro" según el lado de la transferencia, el título del pago de resumen y la manual con su categoría.
  - La lectura del parámetro de la URL en cada página dueña, si queda como función pura (por ejemplo, validar el id o el vencimiento).
- Los componentes, la navegación y los diálogos no tienen tests automáticos: el proyecto no tiene el stack de DOM. Se prueban a mano o con Playwright.

## Out of Scope

- Mostrar los ajustes de sistema en la lista. Se decidió no mostrarlos: si hace falta verlos, es otra decisión.
- Filtros nuevos en Transacciones (por origen o por categoría) y un modo "todos" del filtro de ingreso o gasto.
- Que la búsqueda encuentre por el título armado (la otra cuenta de una transferencia o la tarjeta de un pago de resumen); sigue buscando por la descripción.
- Las compras y suscripciones de tarjeta: no son transacciones y no aparecen en Transacciones ni en el dashboard.
- El resto de la "Deuda conocida" del roadmap: cuenta o categoría eliminada, categoría que cambia de tipo, el tipo que sale de la categoría y el control de tipo con la categoría de la copia eliminada.
- Que la tarjeta del mes use la zona horaria de la configuración en lugar de UTC para saber qué mes es hoy.

## Further Notes

- Al terminar, hay que actualizar: la nota de las historias 55 y 56 en la spec de recurrentes (pasan a cumplidas), la "Deuda conocida" del roadmap (los dos primeros puntos) y el estado de los puntos 1 y 3 de las observaciones pendientes.
- Las transferencias usan el mismo monto en las dos cuentas; esta spec no cambia eso.
- Las rutas de las páginas dueñas ya existen salvo el parámetro nuevo; el detalle de la regla ya tiene su propia ruta con el id.
