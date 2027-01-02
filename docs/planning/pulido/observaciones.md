# Observaciones del pulido (fase 3.11)

Lo que el usuario encuentra al usar la app desde el celular. Lo que ya estaba anotado antes está en `docs/planning/roadmap.md`, en la fase 3.11 y en "Deuda conocida".

El repo es público: no anotar montos ni datos reales.

Cada punto dice la pantalla, el dispositivo (celular, PC o ambos), el tipo (error, cambio, agregado o rediseño), qué pasa, qué se espera, dónde está en el código y su estado.

**Celular de las pruebas:** Xiaomi 11 Lite 5G NE, pantalla de 1080 × 2400. En el navegador debería ser de unos 393 px de ancho (estimado, falta medirlo).

## Observaciones

### 1. Los montos en pesos no muestran los centavos

- **Pantalla:** Dashboard (balances y transacciones recientes) y Transacciones.
- **Dispositivo:** ambos (visto en el celular).
- **Tipo:** cambio.
- **Estado:** hecho (2/1/2027), falta probarlo en el celular. Siempre con dos decimales, en todas las monedas (decisión del usuario). En el celular, las tarjetas de ingresos, gastos y ahorro del mes siguen abreviadas ("$1,2 M").
- **Qué pasa:** los montos en pesos se ven redondeados, sin centavos. Para verlos hay que abrir la transacción.
- **Qué se espera:** ver los centavos sin abrir la transacción.
- **Dónde:** `formatCurrency` (`webapp/src/utils/formatters.ts`) usa 0 decimales para ARS y 2 para las demás monedas. Es a propósito, no un error de datos: el monto guardado tiene los centavos.
- **Alcance:** la función es compartida, así que cambiarla también afecta a Cuentas, Transferencias, Tarjetas, Recurrentes y Reportes.

### 2. Dashboard con dos selectores: moneda y cuenta

- **Pantalla:** Dashboard.
- **Dispositivo:** ambos (visto en el celular).
- **Tipo:** rediseño.
- **Estado:** anotado, sin empezar. Es posible; faltan decisiones.
- **Qué pasa:** hay un solo selector, de cuenta, y todo el dashboard muestra solo esa cuenta.
- **Qué se espera:** reemplazarlo por dos selectores, uno de moneda y otro de cuenta.
- **Dónde:** `DashboardPage.tsx` y `DashboardAccountSelector.tsx` (`webapp/src/features/dashboard/`). En el backend, `AccountBalances`, `MonthlyBalances` y `UpcomingRules` (`SmartPocket.Features/Dashboard/`) piden una cuenta; `RecentTransactions` ya acepta no filtrar por cuenta, pero no filtra por moneda.
- **A decidir:** si la cuenta tiene la opción "Todas", que suma las de la moneda elegida (recomendado: sin eso, la moneda solo acorta la lista de cuentas), y qué se muestra al abrir.
- **Al hacerlo:** con "Todas", ver cómo cuentan las transferencias entre cuentas propias en los ingresos y gastos del mes, para no inflarlos.

### Formulario de transacción manual (puntos 3 a 10)

Objetivo general del usuario: que sea ágil, poner los datos necesarios y aceptar. El código está en `webapp/src/features/transactions/manualForm/`, sobre todo en `ManualTransactionFormModal.tsx`. Los que no dicen su estado están sin empezar.

### 3. El monto no tiene separador de miles

- **Dispositivo:** ambos.
- **Tipo:** cambio. Relacionado con el punto 1: se decide el formato junto.
- **Estado:** hecho (2/1/2027), falta probarlo en el celular. Campo compartido `AmountInput` (`webapp/src/components/`) en todos los formularios con monto (decisión del usuario). Al escribir, el punto vale como coma decimal, porque hay teclados que solo tienen el punto. Revisar en el celular que el teclado deje escribir el signo menos en el saldo inicial de una cuenta.
- **Qué pasa:** al abrir una transacción, el monto se ve sin separador de miles.
- **Qué se espera:** verlo y escribirlo con separador de miles.
- **Dónde:** es un `<Input type="number">`, que no permite mostrar separadores. Hace falta un campo de monto propio. Los demás formularios con monto también usan `type="number"`, así que conviene que sea compartido.

### 4. Orden de los campos

- **Dispositivo:** ambos.
- **Tipo:** cambio.
- **Estado:** hecho (2/1/2027), falta probarlo en el celular.
- **Qué pasa:** hoy el orden es cuenta, tipo, monto, categoría, fecha y descripción.
- **Qué se espera:** tipo, monto, cuenta, categoría, fecha y descripción. Sale de la app que usa el usuario; la fecha después de la categoría lo decidió aparte.

### 5. Con la calculadora abierta hay que scrollear para aceptar el monto

- **Dispositivo:** celular.
- **Tipo:** cambio.
- **Estado:** sin empezar, pero con el punto 4 "Usar resultado" ya entra en una pantalla de 393 × 780. Falta confirmarlo en el celular.
- **Qué pasa:** el botón "Usar resultado" queda fuera de la vista.
- **Qué se espera:** usar la calculadora y aceptar el resultado sin scrollear.
- **Idea del usuario:** se puede resolver al subir el monto (punto 4). La calculadora hoy se muestra debajo de cuenta y tipo; con el orden nuevo sube un campo. Hay que comprobar en el celular si alcanza o si también hay que achicarla (`MiniCalculator.tsx`).

### 6. Categorías usadas hace poco

- **Dispositivo:** ambos.
- **Tipo:** agregado.
- **Qué pasa:** la lista de categorías tiene un solo orden.
- **Qué se espera:** además de la lista actual, ver arriba las últimas usadas, por lo menos 5.
- **Dónde:** el selector de categoría del formulario. Falta un dato del backend: las últimas categorías usadas, por tipo (gasto o ingreso).

### 7. Eliminar, en la esquina izquierda del encabezado

- **Dispositivo:** ambos.
- **Tipo:** cambio.
- **Estado:** hecho (2/1/2027), falta probarlo en el celular. Quedó como un ícono rojo; sigue pidiendo confirmación.
- **Qué pasa:** el botón está abajo, junto a "Cancelar" y "Guardar cambios".
- **Qué se espera:** que esté arriba, en la esquina izquierda, al lado de "Editar transacción".

### 8. Cargar una transacción solo con el teclado

- **Dispositivo:** PC.
- **Tipo:** agregado.
- **Qué se espera:** completar y guardar sin usar el mouse.
- **Dónde:** la calculadora no tiene atajos de teclado: solo responde a sus botones. Falta probar en la PC el resto del recorrido: foco inicial, orden con Tab, selectores y guardar con Enter.

### 9. Se pueden elegir fechas futuras

- **Dispositivo:** ambos.
- **Tipo:** cambio.
- **Estado:** hecho (2/1/2027), falta probarlo en el celular. También en transferencias, compras y suscripciones con tarjeta, y pagos de resumen.
- **Qué pasa:** el campo deja elegir una fecha futura y recién se rechaza al guardar.
- **Qué se espera:** que no se pueda elegir.
- **Dónde:** al campo de fecha le falta el límite `max` con el día de hoy. Al hacerlo, revisar los demás formularios que tampoco aceptan fechas futuras. Relacionado con "Qué día es hoy para el usuario", en la "Deuda conocida" del roadmap.

### 10. Ocultar las etiquetas

- **Dispositivo:** ambos.
- **Tipo:** cambio.
- **Estado:** hecho (2/1/2027), falta probarlo en el celular. Se quitó el campo.
- **Qué pasa:** el campo "Etiquetas (próximamente)" está deshabilitado y ocupa lugar.
- **Qué se espera:** que no se vea.
- **Dónde:** el campo `tags` del formulario y de `manualTransactionSchema.ts`. Es solo de pantalla: el backend no lo usa.

### 11. Transacciones: más lugar para la lista y repensar los filtros

- **Pantalla:** Transacciones.
- **Dispositivo:** ambos (visto en el celular).
- **Tipo:** rediseño.
- **Estado:** anotado, sin empezar. Para debatir antes de implementar.
- **Qué pasa:** los filtros tienen todos un peso parecido y le sacan lugar a la lista. En el celular, cuenta, tipo y período van uno debajo del otro, siempre a la vista; buscar por descripción y ordenar están en "Más filtros".
- **Qué se espera:** que se vea más la lista. Poder ir a la semana, mes o año anterior (ya está en la fase 3.11 del roadmap) y que otros filtros, como descripción y cuenta, sean menos relevantes.
- **Dónde:** `TransactionFilters.tsx` y `useTransactionFilters.ts` (`webapp/src/features/transactions/list/`).
- **A decidir:** qué filtro es el protagonista y cuáles quedan guardados.
- **Propuesta para el debate (de la IA):** una barra compacta con el período y sus flechas, y Gastos o Ingresos al lado o debajo. Cuenta, descripción y orden van detrás de un botón "Filtros", que avisa si hay alguno activo.

### 12. Error al elegir el período "Personalizado" en Transferencias

- **Pantalla:** Transferencias.
- **Dispositivo:** ambos (visto en el celular).
- **Tipo:** error.
- **Estado:** hecho (2/1/2027), falta probarlo en el celular.
- **Qué pasa:** al elegir "Personalizado" se cae la página (confirmado por el usuario).
- **Qué se espera:** que aparezcan las dos fechas y se pueda elegir el rango.
- **Causa (por lectura del código):** la primera vez no hay un rango guardado. `setPeriod` (`webapp/src/features/transfers/useTransferFilters.ts`) cambia el período sin crear uno, y `getPeriodRange` (`webapp/src/utils/dateHelpers.ts`) lanza un error cuando falta. Como el error corta el render, los campos de fecha no llegan a mostrarse.
- **Arreglo propuesto:** el mismo de Transacciones: al elegir "Personalizado", empezar con el mes actual hasta hoy (`getCurrentMonthToDateRange`).

### 13. Recurrentes: más lugar para Próximos y Reglas, menos para los filtros

- **Pantalla:** Recurrentes, pestañas Próximos y Reglas.
- **Dispositivo:** ambos (visto en el celular).
- **Tipo:** rediseño. Relacionado con el punto 11: conviene resolver los filtros de las dos pantallas igual.
- **Estado:** anotado, sin empezar. Para debatir antes de implementar.
- **Qué pasa:** los cinco filtros están siempre a la vista (período o estado, tipo, cuenta, categoría y búsqueda). En el celular van uno debajo del otro, antes de la lista.
- **Qué se espera:** ocultarlos o cambiarlos para que la lista sea lo principal.
- **Dónde:** `UpcomingFilters.tsx`, `RuleFilterPanel.tsx` y `RecurringFilterFields.tsx` (`webapp/src/features/recurring-transactions/`).
- **A decidir:** qué filtro queda a la vista en cada pestaña.

### 14. Recurrentes: al volver del detalle de una regla no se vuelve a donde se estaba

- **Pantalla:** detalle de una regla.
- **Dispositivo:** ambos.
- **Tipo:** error.
- **Estado:** anotado, sin empezar. El usuario lo recuerda de antes; falta verlo con datos cargados.
- **Qué pasa:** al entrar a una regla y volver, no se vuelve al lugar anterior.
- **Qué se espera:** volver a la misma pestaña, con los mismos filtros y a la misma altura de la lista.
- **Causas encontradas en el código:**
  - El enlace a Recurrentes del detalle (`RecurringRuleDetailPage.tsx`) va siempre a `/recurring`, que abre Próximos, aunque se haya entrado desde Reglas.
  - Los filtros viven en la memoria de cada pestaña (`useRuleFilters.ts`, `useUpcomingFilters.ts`) y se pierden al salir, también con el botón de volver del celular.
  - Nada en la app guarda la posición de la lista.
- **Arreglo a evaluar:** filtros en la URL, como la búsqueda y el orden de Transacciones, y que el enlace vuelva a la pantalla anterior.

### 15. Formulario de reglas: orden de los campos más ágil

- **Pantalla:** Recurrentes, crear y editar una regla.
- **Dispositivo:** ambos (visto en el celular).
- **Tipo:** rediseño. Relacionado con el punto 4: conviene que los dos formularios tengan un orden parecido.
- **Estado:** anotado, sin empezar. Falta decidir el orden.
- **Qué pasa:** hoy el orden es tipo, descripción, cuenta, categoría, monto planificado, frecuencia, intervalo, días, "Comienza el", "Termina", vista previa de las fechas y confirmación automática.
- **Qué se espera:** un orden que permita cargar más rápido.
- **Dónde:** `RecurringTransactionFormModal.tsx` y `RecurrencePatternFields.tsx` (`webapp/src/features/recurring-transactions/ruleForm/`).

### 16. Diálogos: aceptar sin scrollear y sin que los botones tapen campos

- **Pantalla:** todos los diálogos con formulario.
- **Dispositivo:** celular.
- **Tipo:** rediseño.
- **Estado:** anotado, sin empezar. Para debatir antes de implementar.
- **Qué se espera:** poder aceptar sin scrollear y sin que los botones tapen campos.
- **Cómo es hoy:**
  - En la transacción manual, los botones están dentro de la parte que se desplaza: hay que bajar hasta el final para guardar.
  - En los demás (reglas, pago de una ocurrencia, categorías, cuentas, transferencias y tarjetas), los botones ya están fijos abajo, pero en el celular ocupan lugar y dejan menos para los campos. Falta ver cuánto molesta en cada uno.
- **Propuesta para el debate (de la IA):** botones fijos abajo en todos, en una sola fila y más bajos, y menos campos a la vista. Otra opción es "Guardar" en el encabezado. Hay que probarlo con el teclado del celular abierto.

### 17. Categorías: el botón "Cancelar" se corta al reordenar

- **Pantalla:** Categorías, modo reordenar.
- **Dispositivo:** celular.
- **Tipo:** error.
- **Estado:** hecho (2/1/2027), falta probarlo en el celular.
- **Qué pasa:** al tocar el botón de reordenar, "Cancelar" queda cortado por el borde de la pantalla: se ve solo la "X", y la página se puede desplazar hacia la derecha.
- **Qué se espera:** ver los dos botones completos, sin desplazamiento horizontal.
- **Causa (por lectura del código):** el encabezado (`webapp/src/features/categories/CategoriesPage.tsx`) pone en una sola fila el título y los botones "Guardar orden" y "Cancelar", y no los pasa a otra línea cuando no entran. Los botones normales no fallan porque en el celular muestran solo el ícono.
- **Arreglo propuesto:** en el celular, mientras se reordena, poner los dos botones en una fila propia debajo del título, mitad y mitad.

### 18. Reportes: tarda en cargar los datos

- **Pantalla:** Reportes.
- **Dispositivo:** celular (servidor también en un celular).
- **Tipo:** error de rendimiento. Relacionado con FR40, en la fase 3.11 del roadmap.
- **Estado:** anotado, sin empezar. La causa no se conoce: hay que medir.
- **Qué pasa:** los datos de Reportes tardan en aparecer.
- **Qué se espera:** que aparezcan enseguida.
- **Dato del usuario:** al volver a entrar no tardó. Puede ser la primera consulta después de un rato o que la pantalla ya tenía los datos guardados.
- **Para medir:** la primera entrada después de un rato sin usar la app, separando cuánto tarda la API y cuánto la pantalla o la red.
- **Sospechas, sin comprobar:** la consulta de las barras recorre todo el historial de las cuentas elegidas, y las transacciones no tienen un índice por fecha.

### 19. Reportes: las barras llegan al techo

- **Pantalla:** Reportes.
- **Dispositivo:** celular.
- **Tipo:** cambio.
- **Estado:** ya está en la "Deuda conocida" del roadmap ("Escala de las barras de Reportes"), con las opciones a evaluar y las descartadas.
- **Novedad:** el usuario lo volvió a notar con el historial importado. Era la condición para decidirlo, así que ya se puede retomar.

### 20. Reportes: las transacciones de una categoría se leen mal

- **Pantalla:** Reportes, transacciones de la categoría elegida.
- **Dispositivo:** ambos (visto en el celular).
- **Tipo:** rediseño.
- **Estado:** anotado, sin empezar. Falta decidir el formato.
- **Qué pasa:** cada tarjeta tiene la categoría como título y, abajo, fecha, cuenta y descripción en una sola línea. Al usuario no le gustan ni las tarjetas ni ese orden.
- **Qué se espera:** otra disposición, quizás agrupadas por fecha como en Transacciones. El usuario duda si agrupar también por cuenta.
- **Dónde:** `GroupTransactions.tsx` (`webapp/src/features/reports/breakdown/`) y `TransactionRow.tsx` (`webapp/src/components/transactionRow/`). La fila es compartida con Transacciones y el dashboard.
- **Propuesta (de la IA):** agrupar por fecha y no por cuenta. En la fila, la descripción como título y la cuenta abajo: la categoría ya está elegida, así que repetirla no aporta. Sin descripción, el título sigue siendo la categoría.

### 21. El scroll vertical a veces no es fluido

- **Pantalla:** sin identificar; el usuario no nombró una en particular.
- **Dispositivo:** celular.
- **Tipo:** error de rendimiento. Relacionado con NFR6 del roadmap (60 FPS al desplazarse).
- **Estado:** anotado, sin empezar. Cuesta reproducirlo: falta saber en qué pantallas pasa y con cuántos datos.
- **Qué pasa:** por momentos el desplazamiento vertical se traba.
- **Qué se espera:** que sea fluido siempre.
- **Sospechas, sin comprobar:** el efecto de vidrio de las tarjetas (`glass-card`), que es pesado de dibujar en un celular, y las listas largas sin límite, que ya están en la "Deuda conocida".
