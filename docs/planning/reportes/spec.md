# Reportes

Type: enhancement
Status: ready-for-agent

> Fase 3.8 de `docs/planning/roadmap.md` (FR35 a FR37, FR78 y FR79). Vocabulario: `GLOSSARY.md` (secciones "Transacciones" y "Reportes").

## Problem Statement

El dashboard muestra los ingresos y gastos del mes actual de una sola cuenta. No responde lo que el usuario se pregunta cuando revisa sus finanzas, cada tanto: cuánto ahorró, en qué gastó, cómo viene cada categoría mes a mes y qué transacciones explican un gasto. Reportes hoy es una página vacía.

La app que usa hoy responde parte de esto, pero cuesta: hay que acertarle a barras muy chicas para ver un monto, las barras con un color por categoría son difíciles de comparar y la información está repartida en tres pestañas casi iguales.

## Solution

Una sola pantalla, Reportes, con tres niveles que se recorren sin salir de ella:

1. **Evolución**: barras de ingresos y gastos por mes o por año. Se toca la columna de un **período** y un panel fijo muestra sus ingresos, sus gastos y su **ahorro**, con monto y porcentaje.
2. **Desglose** del período elegido: una fila por categoría, de gastos o de ingresos, con ícono, monto, porcentaje y una barra horizontal.
3. **Detalle de una categoría**: al tocar una fila, las barras muestran solo esa categoría y abajo aparecen sus transacciones del período.

```
 ← Todas las categorías
 🛒 Supermercado · Diciembre      $ 320.000

    ▂    ▅    ▃    ▆   [▇]     ← gasto en Supermercado
   Ago  Sep  Oct  Nov   Dic

 28/12  Compra semanal            $  85.000
 21/12  Verdulería                $  22.000
```

Se ve una sola moneda por vez, con una o varias cuentas de esa moneda.

## User Stories

### Evolución

1. Como usuario, quiero ver barras de ingresos y de gastos por mes, para saber de un vistazo cómo vengo.
2. Como usuario, quiero cambiar entre ver por mes y por año, para mirar el corto plazo o el largo.
3. Como usuario, quiero que al entrar esté elegido "Mes" con el mes actual, para empezar por lo más reciente.
4. Como usuario, quiero elegir un período tocando cualquier parte de su columna, para no tener que acertarle a una barra chica.
5. Como usuario, quiero ver los montos del período elegido en un panel fijo, para leerlos sin un tooltip.
6. Como usuario, quiero distinguir qué período está elegido, para saber a qué corresponden el panel y el desglose.
7. Como usuario, quiero ver el ahorro del período con su monto y su porcentaje sobre los ingresos, para saber cuánto me quedó.
8. Como usuario, quiero que un ahorro negativo se vea como negativo, para notar que gasté más de lo que ingresó.
9. Como usuario, quiero ver "—" en el porcentaje cuando el período no tiene ingresos, para no leer un número sin sentido.
10. Como usuario, quiero deslizar las barras hacia atrás hasta mi primera transacción, para revisar años anteriores.
11. Como usuario, quiero que un mes sin transacciones ocupe su lugar sin barra, para que la línea de tiempo no engañe.
12. Como usuario, quiero que la altura de las barras se ajuste a los períodos que estoy viendo, para que la inflación no deje invisibles los meses viejos.
13. Como usuario, quiero ver 5 meses a la vez en el celular y 12 en escritorio, para que las columnas sean cómodas de tocar.
14. Como usuario, quiero que la vista por año funcione igual que la de meses y empiece en el año actual, para no aprender otra pantalla.
15. Como usuario, quiero elegir períodos con el teclado, para no depender del mouse.

### Desglose

16. Como usuario, quiero ver las categorías del período ordenadas de mayor a menor monto, para saber en qué se me fue la plata.
17. Como usuario, quiero ver el monto y el porcentaje de cada categoría con una barra horizontal, para comparar su peso.
18. Como usuario, quiero cambiar el desglose entre Gastos e Ingresos, para ver también de dónde vino la plata.
19. Como usuario, quiero que las barras de la evolución no cambien al pasar de Gastos a Ingresos en el desglose, para no perder el panorama.
20. Como usuario, quiero ver las transferencias agrupadas en "Transferencias", para que el desglose sume el total aunque no tengan categoría.
21. Como usuario, quiero que una transferencia entre dos cuentas elegidas no cuente, y que una con una cuenta no elegida cuente como gasto o como ingreso, para ver solo la plata que entró o salió de lo que estoy mirando.
22. Como usuario, quiero ver los pagos de resumen agrupados en "Tarjeta de crédito", en el mes en que pagué, para que cuente lo que salió de mis cuentas.
23. Como usuario, quiero que los ajustes de sistema no cuenten, para que el saldo inicial de una cuenta no parezca un ingreso.
24. Como usuario, quiero que mis categorías cuenten todas igual, incluida "Compra dolares", para que el reporte refleje lo que registré.
25. Como usuario, quiero que los montos del desglose sumen el total del panel, para confiar en los números.
26. Como usuario, quiero un mensaje cuando el período no tiene gastos o ingresos, para saber que no es un error.

### Categoría elegida

27. Como usuario, quiero tocar una categoría y ver en las barras solo su evolución, para saber si vengo gastando más en ella.
28. Como usuario, quiero ver las transacciones de esa categoría en el período, de la más nueva a la más vieja, para entender el monto.
29. Como usuario, quiero tocar otro período sin salir de la categoría, para comparar sus transacciones mes a mes.
30. Como usuario, quiero un mensaje cuando la categoría no tiene transacciones en ese período.
31. Como usuario, quiero volver a todas las categorías conservando el período, para seguir mirando.
32. Como usuario, quiero tocar "Transferencias" y ver las del período que cuentan, para saber adónde fue la plata.
33. Como usuario, quiero tocar "Tarjeta de crédito" y ver los pagos de resumen del período, sin los consumos, para no mezclar lo pagado con lo consumido.
34. Como usuario, quiero ver la cuenta de cada transacción, porque el reporte puede juntar varias.
35. Como usuario, quiero tocar una transacción e ir a la página donde se edita según su origen, para corregirla donde corresponde.
36. Como usuario, quiero volver atrás y encontrar el mismo período y la misma categoría, con los datos al día, para seguir donde estaba.

### Moneda y cuentas

37. Como usuario, quiero elegir la moneda y después una o varias cuentas de esa moneda, para no mezclar pesos con dólares.
38. Como usuario, quiero empezar con todas las cuentas en la moneda de mi cuenta principal, para tener el panorama completo sin configurar nada.
39. Como usuario, quiero no ver el selector de moneda si todas mis cuentas son de la misma, para no tener un control que no sirve.
40. Como usuario, quiero que se recuerden la moneda y las cuentas entre visitas, para no elegirlas cada vez.
41. Como usuario, quiero que, si elegí todas las cuentas, una cuenta nueva de esa moneda entre sola en el reporte.
42. Como usuario sin cuentas, quiero un mensaje que me indique crear una, para saber cómo seguir.
43. Como usuario sin transacciones, quiero un mensaje que lo diga, para no ver un gráfico vacío.

## Implementation Decisions

### Qué se cuenta

- Reportes parte de la misma regla que Transacciones y el dashboard: todas las transacciones menos los ajustes de sistema. Se reutiliza la regla existente, no se copia.
- Además, deja afuera las dos transacciones de una transferencia cuando sus dos cuentas están elegidas: esa plata no salió de lo que se está mirando. Si la otra cuenta no está elegida, la transferencia cuenta, en el grupo "Transferencias". Vale igual en la evolución, el desglose y las transacciones de un grupo, así que las tres consultas comparten la regla.
- Ejemplo: sueldo de $1.000.000 y gastos de $700.000 en Banco, y $200.000 transferidos de Banco a Mercado Pago. Con las dos cuentas: ingresos $1.000.000, gastos $700.000, ahorro $300.000 (30 %). Solo con Banco: ingresos $1.000.000, gastos $900.000, ahorro $100.000 (10 %).
- Con una sola cuenta, un mes de Reportes coincide con el total de Transacciones para ese mes.
- El tipo (ingreso o gasto) es el de la transacción. El mes es el de su fecha efectiva.
- Cada transacción pertenece a un solo grupo del desglose: su categoría si es manual o de una ocurrencia, "Transferencias" si es de una transferencia, o "Tarjeta de crédito" si es un pago de resumen. Los dos últimos salen del origen: no son categorías guardadas.
- No hay cambios en la base de datos.

### Backend

- Feature nueva `Reports`, con su controller y tres consultas. Las tres reciben las cuentas elegidas:
  - **Evolución**: recibe además la agrupación (mes o año) y, si hay una categoría elegida, el grupo y el tipo. Devuelve la lista completa de períodos con ingresos y gastos, desde el de la primera transacción de esas cuentas hasta el actual, con los vacíos en cero. Con un grupo elegido, el rango de períodos no cambia: solo cambian los montos.
  - **Desglose**: recibe el período y el tipo. Devuelve los grupos con su monto, de mayor a menor. Una categoría trae id, nombre e ícono; los otros dos grupos, solo cuál son.
  - **Transacciones de un grupo**: recibe el período, el tipo y el grupo. Devuelve la misma fila que Transacciones, con su proyección compartida, de la más nueva a la más vieja.
- El grupo se identifica por su clase (categoría, transferencias o tarjeta de crédito) y, si es una categoría, su id.
- Las tres validan que haya al menos una cuenta, que existan y que sean de la misma moneda. Es la garantía de que nunca se suman monedas distintas, aunque la pantalla no lo permita.
- Los montos se suman en la base; no se traen todas las transacciones para sumarlas.
- "Hoy" sale de la zona horaria configurada (`UserClock`), no de UTC.
- El backend devuelve montos. El ahorro y los porcentajes los calcula el frontend.

### Frontend

- Reportes es una feature de dominio nueva, `reports`: no importa otras features. La fila de transacción ya es un componente compartido.
- **El gráfico** es un componente propio con HTML y CSS, aislado para poder cambiarlo por una librería. Recibe los períodos con su etiqueta y sus series (dos sin categoría elegida, una con ella) y el período elegido, y avisa cuál se tocó. El scroll, la escala, cuántos períodos entran y el dibujo son internos: el resto de la pantalla no depende de ellos. No recibe tipos de la API.
- Cada columna es un botón que ocupa todo el alto, con un nombre accesible que incluye el período y sus montos.
- El gráfico se abre con el período elegido a la vista. La escala usa el valor más alto entre los períodos visibles, y los que ya no se ven también pesan: la mitad cada 6 columnas de distancia en el celular y cada 10 en escritorio, donde una misma barra sigue a la vista mientras se desliza. Así, cuando un pico sale de la vista, las demás barras crecen de a poco y no saltan al techo. El cambio es suave mientras se desliza (cambiado el 28/12/2026, después de la prueba a mano).
- **Porcentajes**: el del ahorro es sobre los ingresos; el de cada grupo, sobre el total del tipo elegido. Se muestran con un decimal ("32,4 %").
- **Al cambiar de agrupación**, se elige siempre el período actual: el año actual al pasar a "Año" y el mes actual al pasar a "Mes". La categoría elegida se conserva.
- **Al cambiar de moneda o de cuentas** se conservan el período y la categoría. Si el período queda fuera del rango de las cuentas nuevas, se elige el actual. No se puede dejar la selección sin ninguna cuenta.
- Con una categoría elegida, el selector Gastos / Ingresos no se muestra: el tipo es el de la fila que se tocó. "Transferencias" puede ser gasto o ingreso.
- **Qué se recuerda**: la moneda y las cuentas, en localStorage, donde "todas" se guarda como tal y no como una lista de ids. Una cuenta guardada que ya no existe se ignora. La agrupación, el período, el tipo y la categoría van en la URL, así volver atrás desde otra página los recupera y entrar desde el menú empieza de cero. Elegir una categoría suma una entrada al historial, y volver atrás lleva al desglose con el último período elegido; "Todas las categorías" hace lo mismo. Los demás cambios reemplazan la entrada (cambiado el 28/12/2026, después de la prueba a mano: antes la categoría también la reemplazaba y volver atrás salía de Reportes). Un valor inválido en la URL se reemplaza por el inicial.

### Ir a editar

- La fila lleva a la página dueña de su origen, con las rutas que ya existen para ocurrencias, transferencias y pagos de resumen.
- Para las manuales, Transacciones suma un parámetro en la URL que abre el diálogo de una transacción por id, igual que Transferencias: abre aunque no entre en los filtros y, al cerrarlo, se quita reemplazando la entrada del historial.
- En Transacciones y en los recientes del dashboard, la fila manual sigue abriendo su diálogo en la misma pantalla.

### Caché

- Reportes tiene su propia clave. La invalida toda mutación que hoy invalida `dashboard` (transacciones, transferencias, recurrentes, pagos de resumen, tarjetas y cuentas) y también editar una categoría, porque el desglose muestra su nombre e ícono.

## Testing Decisions

- Un buen test comprueba lo que devuelve la consulta o la función a partir de sus datos, no cómo lo calcula.
- **Backend: los handlers de las tres consultas**, con tests de integración sobre SQLite en memoria (`IntegrationTestFixture`). Antecedentes: `MonthlyBalancesQueryHandlerIntegrationTests` y `TransactionListQueryHandlerIntegrationTests`. Los datos salen de `TransactionOriginsTestData`, que ya arma una transacción de cada origen.
  - Evolución: suma todos los orígenes menos los ajustes, por mes y por año; incluye los períodos vacíos; empieza en la primera transacción y termina en el actual; con un grupo, cambia los montos y no el rango.
  - Desglose: agrupa por categoría, "Transferencias" y "Tarjeta de crédito"; ordena por monto; la suma coincide con la evolución de ese período y tipo.
  - Transacciones de un grupo: devuelve las de cada clase de grupo, y su suma coincide con el monto del desglose.
  - Varias cuentas: una transferencia entre dos cuentas elegidas no aparece en ninguna de las tres consultas; con una sola de ellas elegida, cuenta como gasto o como ingreso según el lado.
  - Rechaza cuentas de distinta moneda, inexistentes o una lista vacía.
- **Frontend: funciones puras con Vitest** en entorno node. Antecedentes: `transactionFilterParams.test.ts`, `transferLink.test.ts` y `transactionRowRoute`.
  - Leer y escribir el estado de la URL, con valores faltantes e inválidos.
  - Resolver la moneda y las cuentas a partir de lo guardado y de las cuentas que existen.
  - Ahorro y porcentajes: ahorro negativo, sin ingresos y redondeo a un decimal.
  - Escala de las barras según los períodos visibles, incluido el caso de todos en cero.
  - Ruta de una fila manual y lectura de su parámetro en Transacciones.
- Los componentes, el scroll y la navegación no tienen tests automáticos: el proyecto no tiene el stack de DOM. Se prueban a mano o con Playwright, en tamaño de celular y de escritorio.

## Out of Scope

- Agrupar por semana o por día.
- Comparar una categoría con su promedio.
- Presupuestos, ajuste por inflación, proyección de fin de mes y exportación.
- Convertir entre monedas o mostrar un total de varias.
- Repartir los pagos de resumen por categoría o mostrar los consumos de la tarjeta.
- El monto único en transferencias entre monedas distintas: `docs/planning/transferencias-entre-monedas/issues/01-monto-unico-entre-monedas.md`. Mientras exista, una transferencia así también se ve mal en Reportes.
- Que la tarjeta del mes del dashboard use la zona horaria configurada ("Deuda conocida" del roadmap).
- Filtrar por categoría en Transacciones.

## Further Notes

- El historial desde 2022 va a aparecer cuando se importen los datos, en la fase 3.9. No hace falta nada especial en Reportes.
- Al terminar, hay que marcar los FR de la fase 3.8 en el roadmap.
