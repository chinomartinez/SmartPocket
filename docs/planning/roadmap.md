# SmartPocket Web App - Roadmap de Desarrollo

Este documento define el plan de desarrollo para la aplicación web SmartPocket.

**Documentos de referencias**

- [Product Brief](product-brief-SmartPocket-2026-02-28.md)
- [Web Application Requirement](web-application-requirements.md)

## Estado Actual del Proyecto

- **Fase Actual**: Fase 3 - Desarrollo del MVP
- **Hecho**: fases 3.1 a 3.8 y 3.10
- **Próxima fase**: 3.9 - Falta el corte: repetir la mudanza con un backup nuevo
- **Última Actualización**: 2/1/2027

---

## Fases de Desarrollo

### Fase 1: Estructuración del Proyecto (Completado)

**Logros principales**:

- Stack base: React 19 + TypeScript strict + Vite + Tailwind CSS v4
- Integración shadcn/ui con sistema de colores custom (namespace `sp-blue`, `sp-purple`)
- Arquitectura feature-first + Component Module Pattern
- Layout básico (Header, Sidebar, Dashboard) con glassmorphism
- Alias `@/` para imports absolutos
- Preparación para React Router (tags `<a>` como placeholders)

### Fase 2: Mejoras en la Interfaz de Usuario (Completado)

**Logros principales**:

- Layout optimizado: grid 5 columnas con proporciones 60/40, spacing responsive
- Microinteracciones: hover effects (scale, shadow), animaciones de iconos con group-hover
- Glassmorphism estandarizado: utility classes `.glass-card`, `.glass-card-strong`, `.glass-card-hover`
- Componente UpcomingPayments con mock data implementado

### Fase 2.5: Integración con Backend API (Completado)

**Logros principales**:

- Dependencias instaladas: react-router-dom v7, axios, @tanstack/react-query
- React Router: rutas configuradas, PrivateRoute, active state en Sidebar, página 404
- TanStack Query: QueryClient con staleTime 5min, retry 1, refetchOnWindowFocus false
- Axios: instancia base con interceptors, timeout 10s, proxy de desarrollo hacia API .NET
- Estructura de carpetas: `src/api/` y `src/router/` creadas

### Fase 2.6: Calidad y Robustez (Completado)

**Logros principales**:

- **API Layer refactorizada**: `spApiClient.ts` con tipos `ApiResponse<T>` y `RequestConfig`, abstracción sobre Axios, error handling integrado
- **Error Handling**: ErrorBoundary, Toast centralizado (sonner), ErrorAlert, errorLogger, integración con TanStack Query (QueryCache/MutationCache)
- **Testing básico**: Vitest + Testing Library configurado, tests para formatters y utilidades, coverage básico
- **Documentación**: Patrones de Services y Hooks documentados en copilot-instructions.md
- **Pospuesto**: MSW (backend disponible), Zustand (no necesario aún), Skeleton loaders (se crearán en Fase 3)

### Fase 3: Desarrollo del MVP (En Progreso)

**Objetivo**: Implementar funcionalidades core con integración completa al backend API .NET.

**Orden de Implementación**: Cuentas → Categorías → Transacciones → Transferencias → Próximos Pagos → Dashboard Real → Tarjetas de crédito → Gráficos → Importar desde el backup → Puesta en producción → Pulido → Validación

La puesta en producción va después de los gráficos y la importación, con todas las funciones hechas, y antes del pulido, para pulir con lo que aparezca en el uso real.

**Después del MVP:** tags en transacciones (FR12), validar el saldo en transferencias (FR20) y tests E2E (NFR24).

---

#### 3.1: Account Management

**Estado:** ✅ **Ya implementado 100%**

**Resultado de Usuario:** El usuario puede gestionar múltiples cuentas financieras con diferentes monedas, ver balances actualizados automáticamente, y mantener control completo sobre sus cuentas activas/inactivas.

**FRs**

- [x] FR1: Crear cuentas financieras con nombre, moneda, balance inicial
- [x] FR2: Ver lista de cuentas activas con balances actuales
- [x] FR3: Editar detalles de cuenta (nombre, moneda)
- [x] FR4: Eliminar cuentas con soft delete
- [x] FR5: Cálculo automático de balances desde transacciones/transferencias

**Referencias:**

- Sirve como base para Epic 3 (Transaction Management) y Epic 4 (Inter-Account Transfers)

---

#### 3.2: Category Management

**Estado:** ✅ **Ya implementado 100%**

**Resultado de Usuario:** El usuario puede organizar sus transacciones con categorías personalizadas, asignar colores e íconos para identificación visual rápida, y priorizar categorías frecuentes mediante reordenamiento manual.

**FRs**

- [x] FR6: Crear categorías con tipo (ingreso/gasto)
- [x] FR7: Asignar colores e íconos a categorías
- [x] FR8: Editar detalles de categoría
- [x] FR9: Eliminar categorías con soft delete y validación
- [x] FR10: Ver lista de categorías organizadas por tipo
- [x] FR10b: Reordenar categorías manualmente

**Referencias:**

- Sirve como base para Fase 3.3 (Transaction Management) y Fase 3.4 (Inter-Account Transfers)

---

#### 3.3: Transaction Management

**Estado:** ✅ **Ya implementado** (FR12 diferido post-MVP)

**Resultado de Usuario:** El usuario puede registrar ingresos y gastos diarios con velocidad (<30s), usar mini calculadora integrada para sumar componentes de gastos compuestos, filtrar y buscar transacciones históricas, y gestionar sus finanzas con tags opcionales y descripciones.

**FRs**

- [x] FR11: Registrar transacciones con fecha, monto, cuenta, categoría, descripción
- [] FR12: Agregar tags opcionales a transacciones (Diferido post-MVP)
- [x] FR13: Editar detalles de transacción
- [x] FR14: Eliminar transacciones con soft delete y recalculación de balances
- [x] FR15: Filtrar transacciones por cuentas, tipo, periodo o description
- [x] FR16: Buscar transacciones en tiempo real
- [x] FR17: Ver historial de transacciones ordenado por fecha
- [x] FR47: Usar mini calculadora integrada en modal de transacciones
- [x] FR48: Ver listado de transacciones recientes, ordenados por fecha.

---

#### 3.4: Inter-Account Transfers

**Estado:** ✅ **Ya implementado 100%** (FR20 diferido post-MVP)

**Resultado de Usuario:** El usuario puede mover dinero entre sus cuentas de forma segura, con actualización automática de balances, capacidad de editar/eliminar transferencias con recalculación correcta, y filtrado por periodo de tiempo.

**FRs:**

- [x] FR18: Crear transferencias entre cuentas
- [x] FR19: Actualización automática de balances en ambas cuentas
- [] FR20: Validar balance suficiente en cuenta origen (Diferido post-MVP)
- [x] FR21: Editar transferencias
- [x] FR22: Eliminar transferencias
- [x] FR23: Ver historial de transferencias filtrado por periodo

---

#### 3.5: Recurring Financial Events

**Estado:** ✅ Implementado (unido a main el 19/12/2026)

**Pendiente:**

- El ticket 14 (cuenta o categoría eliminada) quedó postergado y después se reemplazó por la regla "no se elimina lo que está en uso": ver "Cuenta o categoría eliminada" en la Deuda conocida.

**Resultado de Usuario:** El usuario puede planificar pagos e ingresos recurrentes (facturas, salarios, suscripciones), marcarlos como pagados para convertirlos en transacciones, y gestionar patrones de recurrencia automática (diario, semanal, mensual, anual).

**FRs:**

- [x] FR24: Crear próximos pagos con recurrencia
- [x] FR25: Crear próximos ingresos con recurrencia
- [x] FR26: Marcar próximos pagos/ingresos como pagado
- [x] FR27: Generación automática de entradas recurrentes
- [x] FR28: Editar detalles de próximo pago/ingreso
- [x] FR29: Eliminar entradas de próximos pagos/ingresos
- [x] FR30: Ver lista de próximos eventos financieros

---

#### 3.6: Financial Overview Dashboard

**Estado:** ✅ Implementado 100%

Los recientes y la tarjeta de ingresos y gastos del mes incluyen las transacciones de todos los orígenes menos los ajustes de sistema.

**Resultado de Usuario:** El usuario puede ver su estado financiero consolidado de un vistazo (balance total, ingresos, gastos, ahorros), revisar transacciones recientes, ver próximos pagos pendientes, y filtrar datos por rangos de fecha para análisis operacional rápido.

**FRs:**

- [x] FR31: Ver tarjetas de resumen financiero consolidado
- [x] FR32: Ver transacciones recientes de todas las cuentas
- [x] FR33: Ver próximos pagos/ingresos en dashboard
- [x] FR34: Filtrar datos de dashboard por rangos de fecha

---

#### 3.7: Credit Card Management

**Estado:** ✅ Implementado 100%

**Objetivo:** Permitir al usuario administrar tarjetas de crédito y registrar el ciclo completo de sus consumos: compras en cuotas, suscripciones, armado de resúmenes y asociación de pagos reales.

**Resultado de Usuario:** El usuario puede conocer el estado de sus tarjetas, registrar consumos con o sin cuotas, administrar suscripciones, revisar y confirmar los resúmenes según sus fechas reales de cierre, y registrar los pagos efectuados sin perder la trazabilidad entre compra, cuota, resumen y transacción.

**Orden de Implementación:** Tarjetas → Compras y suscripciones → Preview y resúmenes → Pagos de resúmenes

##### 3.7.1: Credit Card Management

**FRs**

- [x] FR49: Crear tarjetas de crédito con nombre, moneda, límite, ícono, día de cierre sugerido y día de vencimiento
- [x] FR50: Ver listado de tarjetas de crédito con límite y uso estimado
- [x] FR51: Editar los datos configurables de una tarjeta de crédito
- [x] FR52: Eliminar tarjetas de crédito mediante soft delete
- [x] FR53: Ocultar en cascada las compras, suscripciones y cuotas asociadas a una tarjeta eliminada

##### 3.7.2: Credit Card Purchases & Subscriptions

**FRs**

- [x] FR54: Registrar compras con categoría, moneda, descripción, fecha efectiva, monto total y cantidad de cuotas
- [x] FR55: Generar todas las cuotas de una compra en cuotas al momento de crearla, con monto fijo y sin resumen asociado inicialmente
- [x] FR56: Registrar suscripciones con monto variable por período y fecha efectiva
- [x] FR57: Ver compras y suscripciones filtradas por tarjeta, tipo y estado
- [x] FR58: Editar compras y suscripciones respetando las restricciones de cuotas y resúmenes ya relacionados
- [x] FR59: Eliminar compras y suscripciones según las reglas de integridad del dominio
- [x] FR60: Cancelar suscripciones con confirmación, registrando la fecha de cancelación y deteniendo cargos posteriores
- [x] FR61: Calcular y mostrar el estado de la compra completa: en proceso, pagada o finalizada
- [x] FR62: Calcular y mostrar el estado de la suscripción: activa o cancelada

##### 3.7.3: Credit Card Statements & Installments

**FRs**

- [x] FR63: Generar un preview de resumen sin persistirlo, usando la fecha de cierre real
- [x] FR64: Mostrar en el preview cuotas y cargos sugeridos anteriores al cierre
- [x] FR65: Mostrar en el preview cuotas y cargos pendientes del pool que todavía no fueron asignados
- [x] FR66: Incluir o excluir libremente cuotas y cargos sugeridos o pendientes antes de confirmar el resumen
- [x] FR67: Generar el cargo del período de una suscripción al incluirla en el preview del resumen
- [x] FR68: Confirmar y crear un resumen con las cuotas y cargos seleccionados
- [x] FR69: Ver resúmenes ordenados por fecha de cierre, con estado cerrado, parcialmente pagado o pagado
- [x] FR70: Editar o eliminar resúmenes cerrados sin pagar, devolviendo sus cuotas al pool
- [x] FR71: Impedir cambios sobre las cuotas incluidas en un resumen pagado

##### 3.7.4: Credit Card Statement Payments

**FRs**

- [x] FR72: Registrar uno o más pagos para un resumen mediante transacciones asociadas
- [x] FR73: Registrar pagos de un resumen en cualquier moneda soportada
- [x] FR74: Ver para cada resumen los totales incluidos por moneda y los pagos registrados, sin calcular diferencias entre monedas
- [x] FR75: Editar los pagos y sus transacciones mediante el contrato bulk
- [x] FR76: Editar el monto de un cargo de suscripción incluido en un resumen cerrado. No se edita un resumen pagado
- [x] FR77: Eliminar un resumen pagado con confirmación explícita, incluyendo sus transacciones asociadas y devolviendo sus cuotas al pool

**Decisiones del módulo:**

- Los datos son registros manuales; no hay sincronización bancaria.
- Los pagos se registran en la moneda real de la cuenta, sin conversión entre monedas.
- No se calculan diferencias entre monedas.
- Un resumen solo se edita mientras está cerrado; con pagos, hay que eliminarlos primero.
- Eliminar una tarjeta oculta sus compras, suscripciones y resúmenes, y quita sus pagos de cuentas y dashboard.
- Los cargos manuales no forman parte del alcance.

**Referencias:**

- Diseño funcional: `backend/src/SmartPocket.Domain/CreditCards/smart-pocket-tarjeta-credito-diseno.md`
- Endpoints actuales: `CreditCardsController`, `CreditCardPurchasesController`, `CreditCardSubscriptionsController` y `CreditCardStatementsController`
- Las cuotas no se gestionan como un CRUD independiente: se generan desde las compras y se asignan o liberan al confirmar, editar o eliminar resúmenes.

---

#### 3.8: Data Visualization & Analytics

**Estado:** ✅ Implementado 100%. Spec: `docs/planning/reportes/spec.md`.

**Falta:** probarla en el celular. Qué probar: `docs/planning/reportes/prueba-en-celular.md`. Cómo abrir la app: `docs/technical/app-en-celular.md`.

**Resultado de Usuario:** El usuario puede revisar cada tanto, en la pantalla Reportes, cuánto ganó, gastó y ahorró por mes o por año, en qué categorías, y llegar hasta las transacciones que lo explican.

**FRs:**

- [x] FR35: Ver el desglose de gastos o de ingresos del período por categoría, con monto, porcentaje y barra horizontal, ordenado por monto
- [x] FR36: Ver la evolución de ingresos y gastos en un gráfico de barras, con el ahorro del período elegido (monto y porcentaje sobre los ingresos)
- [x] FR37: Ver los reportes por mes o por año y elegir el período tocando su columna
- [x] FR78: Elegir la moneda y una o varias cuentas de esa moneda
- [x] FR79: Tocar una categoría para ver su evolución en las barras y sus transacciones del período

**Decisiones:**

- **Pantalla.** Una sola, sin pestañas: arriba las barras, abajo el desglose, con un selector Gastos / Ingresos que cambia solo el desglose.
- **Barras.** Dos por período, ingresos y gastos, sin colores por categoría. Se toca toda la columna, no solo la barra, y los montos van en un panel fijo, no en un tooltip.
- **Períodos a la vista.** 5 meses en el celular y 12 en escritorio, con scroll hacia atrás hasta la primera transacción, sin saltear los meses vacíos. La escala se ajusta de a poco a los períodos a la vista: con una única, la inflación dejaría casi invisibles los meses viejos. La contra es que una barra cambia de altura al deslizar. Se descartó mostrar tramos fijos, cada uno con su escala: un mes podía tener más plata y una barra más baja que el anterior. La vista por año funciona igual.
- **Al entrar.** "Mes", con el mes actual elegido y sin etiqueta de "en curso". Se recuerdan la moneda y las cuentas; el período y la categoría, solo al volver de editar una transacción.
- **Moneda.** Una sola por vista, sin conversiones. Empieza con todas las cuentas en la moneda de la cuenta principal. Si todas las cuentas son de la misma moneda, el selector de moneda no se muestra.
- **Ahorro.** Ingresos menos gastos. Sin ingresos en el período, el porcentaje se muestra como "—". Comprar dólares es un gasto común.
- **Transferencias.** Entre dos cuentas elegidas no cuentan: esa plata no salió de lo que se está mirando. Si la otra cuenta no está elegida, cuentan en la categoría "Transferencias", como gasto o como ingreso. Los ajustes de sistema no cuentan.
- **Pagos de resumen.** Cuentan por lo que se pagó, en el mes del pago, en "Tarjeta de crédito". No se reparten por categoría: los consumos cargados en un resumen pueden ser solo una parte de lo que se paga, y repartirlos daría números falsos. Al tocarla se ven los pagos, no los consumos.
- **Categoría elegida.** Al tocar otro período se mantiene la categoría y cambian sus transacciones. Cada transacción se edita donde corresponde a su origen.
- **Implementación del gráfico.** HTML y CSS propios, sin librería. El componente recibe datos y avisa qué período se eligió; el resto de la pantalla no sabe cómo se dibuja, así se puede pasar a una librería cambiando solo ese componente.

**Fuera de esta fase:** agrupar por semana o día, comparar con el promedio, presupuestos por categoría, ajuste por inflación, proyección de fin de mes y exportación.

---

#### 3.9: Data Import & Migration

**Estado:** 🔄 En curso: mudanza de prueba hecha en desarrollo y en PROD (2/1/2027); falta el corte, con un backup nuevo

**Resultado de Usuario:** El usuario puede pasar a SmartPocket su historial de la app que usa hoy, a partir de un backup, eligiendo qué datos se importan y con validación automática de integridad.

**Detalle:** [spec de la mudanza](mudanza/spec.md).

**Alcance:** una herramienta de uso puntual, sin pantalla ni cambios en el backend: una skill con un script. Al terminar, se comparan los saldos importados con los del backup.

**Origen de los datos:** el backup de la app actual (`.mmbackup`), un ZIP que contiene una base SQLite (`MyFinance.db`). Reemplaza al Excel (decisión del 29/12/2026): trae cuentas, categorías, transacciones y transferencias con sus relaciones y los saldos para validar. El archivo va en `backend/imports/` y no se sube al repo.

**Cuándo se usa:**

- **En producción:** una o dos veces, tres como mucho, después de la puesta en producción (3.10), para empezar a usar SmartPocket con el historial.
- **En desarrollo:** las veces que haga falta, para ajustar la importación y trabajar con datos reales.

**Repetirla:** siempre se arma una base nueva, sin combinar con datos existentes. Hasta el día de corte, la fuente de verdad es la app anterior.

**FRs:**

- [] FR38: Importar datos financieros históricos desde el backup de la app anterior
- [] FR39: Validar integridad de datos durante importación

---

#### 3.10: Puesta en producción

**Estado:** ✅ Hecho (1/1/2027)

**Resultado de Usuario:** El usuario puede usar SmartPocket todos los días desde la computadora y el celular, con acceso restringido y sus datos respaldados.

**Detalle:** [cómo funciona](puesta-en-produccion/README.md) y [qué se probó, qué se decidió y qué falta](puesta-en-produccion/estado.md).

**Tareas:**

- [x] Probar y decidir el alojamiento: un celular viejo como servidor, con Tailscale
- [x] Acceso privado (NFR9), con Tailscale. Sin HTTPS (NFR11), por decisión del usuario: Tailscale ya cifra la conexión
- [x] Base de datos en el servidor, con permisos restringidos (NFR10, NFR28)
- [x] Backup diario en Google Drive, y una prueba de restauración
- [x] Despliegue de una versión con un comando: backup, migraciones y vuelta atrás (parte de NFR26). GitHub la arma al publicar un tag
- [x] Build y tests automáticos en cada push (parte de NFR26)

**Después, cuando el usuario avise:**

- [] Dos semanas de uso real, para medir batería, temperatura y estabilidad
- [] GitHub despliega solo al publicar un tag

**Decisiones:**

- **Costo.** La puesta en producción no puede tener costo: nada de servicios pagos ni de un dominio propio.
- **Acceso.** La API no tiene autenticación, así que nunca se publica en internet sin un login o una red privada adelante.

---

#### 3.11: System Quality & User Experience Polish

**Estado:** ⏳ Pendiente

**Resultado de Usuario:** El usuario experimenta una aplicación pulida y confiable con performance óptima (1000-2000 transacciones sin degradación), acceso multi-dispositivo responsive (desktop/tablet/mobile), navegación por teclado completa, y 0 bugs críticos para adopción definitiva.

**Lista abierta:** el usuario ya sabe que hay más cosas para pulir y las va a ir sumando, sobre todo durante la prueba en PROD. Antes de empezar la fase, repasarla con él.

**FRs:**

- [] FR40: Manejar 1000-2000 transacciones sin degradación de performance
- [] FR41: Preservar datos financieros con soft delete
- [] FR42: Acceso desde navegadores desktop (Chrome, Edge, Brave)
- [] FR43: Acceso desde navegadores móviles con interfaz touch-optimized
- [] FR44: Acceso desde dispositivos tablet con layout responsive
- [] FR45: Cumplir browser support, responsive design, touch-friendly UI
- [] FR46: Conexión a internet activa requerida (online-only en MVP)
- [] Requisitos no funcionales que no se cubren en la 3.10 ni quedan para después del MVP
- [] Quitar la página de prueba `/test-errors` y la de "Configuración", que está vacía
- [] Cambiar el título "Vite + React + TS" y el ícono de Vite por los de SmartPocket (`webapp/index.html`)
- [] Transacciones: botones para ir al período anterior y al siguiente (semana, mes o año). Hoy, para ver el mes anterior hay que elegir "Personalizado" y cargar las fechas
- [] Categorías: los nombres largos de una sola palabra, como "Alimentación", se ven cortados
- [] Reportes: las categorías de un período no salen ordenadas por monto cuando la región del equipo usa coma decimal, como la PC del usuario. Los montos están bien
  - **Causa (confirmada).** Para ordenar decimales en SQLite, EF Core (10.0.12) los lee con la región actual: con `es-AR` toma el punto como separador de miles. Con `en-US` o sin región ordena bien; falta comprobar el celular
  - **Arreglo propuesto.** En `ReportBreakdownQueryHandler`, el único que ordena por monto en la base, ordenar en memoria después de traer los grupos, con un test en `es-AR`

---

#### 3.12: Validación del MVP

**Estado:** ⏳ Pendiente

**Resultado de Usuario:** El usuario reemplaza la app comercial por SmartPocket.

- [] Dos semanas de uso en paralelo con la app actual, sin bugs críticos (NFR17)
- [] Los saldos coinciden con los de la app actual
- [] Dejar de usar la app comercial

---

#### Deuda conocida

**Estado:** ⏳ Quedan cinco puntos abiertos: qué día es "hoy" para el usuario, la escala de las barras de Reportes, las listas sin límite y dos menores (la caché al editar una categoría y los hooks `useLinked*`). Los demás, que surgieron de recurrentes, se resolvieron el 24/12/2026: cada uno dice cómo o por qué se descartó.

**Origen de los puntos de recurrentes:** `docs/planning/recurring-events/observaciones-pendientes.md` (puntos 1, 2, 3 y 7).

- **Qué día es "hoy" para el usuario.** ⏳ Pendiente (31/12/2026). No es parte del despliegue: el usuario lo sacó de la fase 3.10.
  - **Qué pasa.** Parte del backend saca el día de calendario de la hora UTC (`DateOnly.FromDateTime(DateTime.UtcNow)`, `DateTime.UtcNow.Date` o `.AddMonths(-1).Month`), y en Argentina desde las 21 ya es mañana. El saldo inicial y los ajustes de una cuenta, y la cancelación de una suscripción, se guardan con la fecha de mañana. El último día del mes, el dashboard ya muestra el mes siguiente. Los validators y `Transaction` aceptan la fecha de mañana.
  - **Dónde.** `AccountBalancesQueryHandler`, `MonthlyBalancesQueryHandler`, `Transaction`, `CreditCardPurchase`, `CreditCardSubscription` y los validators de transacciones, transferencias, compras, suscripciones y pago de resúmenes.
  - **Límite de `UserClock`.** Se hizo para recurrentes, con una zona fija en la configuración (H37: los viajes quedaron fuera del MVP), y también lo usa Reportes. Fuera de esa zona, "hoy" puede ser otro día. El usuario quiere que se use la zona de donde está.
  - **Opción a evaluar.** La webapp manda la zona del navegador en cada pedido y `UserClock` la usa; si falta o no es válida, usa la configurada. Falta decidir qué zona usa el job de recurrentes, que corre sin navegador. El dominio recibiría la fecha como parámetro, igual que `RecurringTransaction.Cancel(today)`.
  - **Qué no cambia.** `CreatedAt` y `LastModifiedAt` siguen en UTC, y `EffectiveDate` sigue siendo un `DateOnly`: es el día que elige el usuario, no un instante, así que no hace falta guardar la zona en cada transacción.
- **Escala de las barras de Reportes.** ⏳ Pendiente (29/12/2026). Funciona y es usable, pero al usuario no le cierra del todo.
  - **Cómo es hoy.** El mes más alto a la vista ocupa todo el alto, y un pico que ya no se ve pesa la mitad cada 6 columnas en el celular y cada 10 en escritorio. Se ajusta en `webapp/src/features/reports/chart/barScale.ts`.
  - **Qué no cierra.** Una barra que ya se veía cambia de altura al deslizar, y los meses de años viejos llegan al techo igual que los de hoy, aunque sean mucha menos plata: lo único que lo avisa es el "Tope".
  - **Opciones a evaluar.** Que los años viejos queden algo más bajos (la diferencia sería orientativa, no proporcional), dejar aire arriba o cambiar cuánto tarda en olvidar un pico.
  - **Opciones descartadas.** Escala solo de lo que se ve (las barras saltan al techo cuando un pico sale de la vista), escala fija para todo el historial (la inflación deja casi invisibles los meses viejos), techo redondo con líneas de referencia y tramos fijos con su propia escala (un mes con más plata podía tener una barra más baja que el anterior).
  - **Cuándo.** Después de importar el historial (fase 3.9), para decidir con montos reales.
- **Listas de transacciones sin límite.** ⏳ Pendiente (28/12/2026). Las transacciones de una categoría en Reportes y la lista de Transacciones traen y muestran todas las del período, sin paginado. Con pocos datos no se nota, pero un año de una categoría muy usada puede pasar las cien.
  - **Opciones a evaluar.** Un botón "Ver más" o scroll infinito.
  - **Cuándo.** Después de importar el historial (fase 3.9), para decidir con cantidades reales.
- **Editar una categoría no actualiza Transacciones ni el dashboard.** ⏳ Pendiente, menor (29/12/2026). Pueden mostrar un rato el nombre o el ícono anterior, hasta que se vuelven a pedir los datos. Los montos no cambian.
  - **Causa.** `useUpdateCategory` (`webapp/src/api/services/categories/useCategories.ts`) invalida `categories` y `reports`, pero no `transactions` ni `dashboard`. Al corregirlo, revisar qué otras pantallas muestran la categoría.
- **Hooks `useLinked*` repetidos.** ⏳ Pendiente, menor (29/12/2026). Los cuatro que abren un diálogo a partir de un parámetro de la URL son casi iguales. No afecta el uso.
  - **Opción a evaluar.** Un hook compartido en `webapp/src/hooks/`. Toca varias features, por eso no se hizo en Reportes.
- **Transacciones de todos los orígenes (feature nueva).** ✅ Resuelto el 24/12/2026 (`docs/planning/transacciones-todos-los-origenes/`). Transacciones, los recientes y los ingresos y gastos del mes muestran y suman todos los orígenes menos los ajustes de sistema, que solo se ven en el saldo. Cada origen se edita o elimina desde su propia feature: la manual desde Transacciones, la de una ocurrencia desde la regla, la transferencia desde Transferencias y el pago de resumen desde la tarjeta. Cumple del todo las historias 55 y 56 de la spec de recurrentes.
- **Renombrar los casos de uso de Transactions a Manual\*.** ✅ Resuelto el 21/12/2026, en el ticket 01 de la misma feature.
- **Cuenta o categoría eliminada.** ✅ Resuelto el 21/12/2026 con una regla provisoria: **una cuenta o una categoría en uso no se puede eliminar** (H8 de la spec de recurrentes). Decisión del usuario.
  - **Qué pasaba.** Eliminar era un soft delete que no avisaba. Lo que la usaba seguía apuntando a ella y el filtro global de eliminadas lo escondía: con una clave obligatoria la fila desaparecía (transacciones de la cuenta, transferencias, reglas, ocurrencias, compras y suscripciones con tarjeta); con la categoría opcional de una transacción, Transacciones y Recientes daban error. El job seguía procesando las reglas y, con confirmación automática, registraba pagos en la cuenta eliminada.
  - **Qué es "en uso".** Cualquier cosa no eliminada que la referencia. Cuenta: transacciones de cualquier origen (manuales, transferencias, pagos de resumen y de recurrentes), reglas y ocurrencias guardadas de reglas que hoy usan otra cuenta. Categoría: lo mismo, más compras y suscripciones con tarjeta. Los ajustes del sistema (saldo inicial y cambios de saldo) no cuentan: solo afectan a su cuenta y se eliminan con ella; si contaran, ninguna cuenta con saldo inicial se podría eliminar (decisión del usuario). Las categorías del sistema tampoco se pueden eliminar.
  - **Cómo funciona.** La consulta de uso (`IAccountUsageQueryHandler`, `ICategoryUsageQueryHandler`) la comparten el endpoint `GET /accounts/{id}/usage` o `GET /categories/{id}/usage` y la eliminación, que la rechaza si está en uso. El diálogo de eliminar la pide al abrirse y decide solo con la respuesta nueva: si está en uso, dice qué la usa y solo ofrece "Cerrar". Eliminar una categoría no invalida otras cachés: solo se elimina si nada la usa, así que nada la muestra.
  - **Opciones descartadas.** Eliminar en cascada (cambia saldos hacia atrás y deja cruces sin resolver: la otra mitad de una transferencia, el pago de un resumen); filtrar por cuenta todo lo que le pertenece (no sirve para la categoría, que no es dueña de la transacción); archivar y reasignar a otra categoría. Archivar y reasignar quedan para más adelante, si el bloqueo molesta en el uso real: una cuenta o categoría con historial hoy no se puede sacar.
  - **Reemplaza al ticket 14 de recurrentes**, que proponía cancelar las reglas activas al eliminar: con la regla nueva no hay reglas que cancelar ni copias con una cuenta o categoría eliminada.
  - **Datos viejos.** Una base de desarrollo con referencias a cuentas o categorías ya eliminadas se regenera; no hay migración de limpieza.
- **Categoría que cambia de tipo.** ✅ Resuelto el 22/12/2026: **el tipo de una categoría en uso no se cambia**, con la misma definición de "en uso" que la eliminación (`ICategoryUsageQueryHandler`). Decisión del usuario.
  - **Qué pasaba.** El backend aceptaba el cambio sin revisar nada (la pantalla solo dejaba elegir el tipo al crear). Los saldos y Transacciones no se movían, porque usan el `IsIncome` de la transacción, pero Recurrentes saca el tipo de la categoría: las Vencidas y Programadas pasaban al otro tipo, confirmarlas registraba el signo contrario y editar un pago ya confirmado le daba vuelta el signo.
  - **Cómo funciona.** `CategoryUpdateCommandHandler` rechaza el cambio de tipo si la categoría está en uso, con el error en `IsIncome`; si solo cambian el nombre o el ícono, no consulta el uso. Al editar, el formulario pide el uso al abrirse y habilita el selector de tipo solo con la respuesta nueva; si está en uso, dice qué la usa. Las categorías del sistema no se editan (backend y dominio). Los íconos son distintos para ingreso y para gasto: al crear y al cambiar de tipo, el ícono y el color se eligen (empiezan vacíos), y el formulario valida que el ícono sea de la lista del tipo.
  - **Opciones descartadas.** Mostrar `IsInUse` en la lista de categorías (queda viejo en la caché salvo que cada feature invalide `categories`) y avisar solo con el rechazo del backend al guardar.
- **El tipo sale de la categoría.** ✅ Descartado el 22/12/2026: `IsIncome` se sigue guardando en la transacción y **se valida que coincida con el tipo de la categoría**. Sacarlo no se puede: las transferencias, los ajustes y los pagos de resumen no tienen categoría, y `SignedAmount` es una columna calculada de SQLite, que no puede leer otra tabla. Con el tipo fijo para las categorías en uso, el dato guardado ya no puede contradecir a la categoría.
  - Las transacciones manuales (crear y editar) validan que la categoría sea del tipo elegido, y las compras y suscripciones con tarjeta, que sea de gasto (`CategoryValidators.CategoryOfType`). En el formulario de transacciones, cambiar entre Gasto e Ingreso borra la categoría elegida.
- **Control de tipo con la categoría de la copia eliminada.** ✅ Ya no puede pasar (21/12/2026): una categoría en uso, también por la copia de una ocurrencia, no se puede eliminar. Ver "Cuenta o categoría eliminada".

---

#### Non-Functional Requirements

#### Performance

- **NFR1:** La carga inicial de la aplicación debe completarse en menos de 2 segundos en desktop y mobile
- **NFR2:** El tiempo hasta interactividad (TTI) debe ser menor a 3 segundos
- **NFR3:** El Largest Contentful Paint (LCP) debe ser menor a 2.5 segundos
- **NFR4:** Las operaciones CRUD de API deben responder en menos de 500ms
- **NFR5:** Las interacciones de UI deben responder en menos de 100ms
- **NFR6:** El scrolling debe mantener 60 FPS consistentes
- **NFR7:** El feedback de envío de formularios debe ser instantáneo (<50ms)
- **NFR8:** El sistema debe manejar 1000-2000 transacciones sin degradación de performance

#### Security & Data Protection

- **NFR9:** Todos los datos financieros deben estar protegidos contra acceso no autorizado mediante permisos de filesystem y acceso restringido al servidor
- **NFR10:** La base de datos debe estar almacenada de forma segura en el servidor con permisos restrictivos y acceso exclusivo vía aplicación backend
- **NFR11:** Las comunicaciones entre frontend y backend deben usar HTTPS en producción
- **NFR12:** Los datos soft-deleted (cuentas, categorías, transacciones) deben preservarse y ser irrecuperables por usuarios
- **NFR13:** El sistema debe validar y sanitizar todos los inputs del usuario para prevenir inyección SQL

#### Reliability & Data Integrity

- **NFR14:** Las operaciones financieras críticas (transacciones, transferencias) deben ser atómicas (ACID compliant)
- **NFR15:** Los balances de cuenta deben recalcularse automáticamente con 100% de precisión después de transacciones/transferencias
- **NFR16:** El sistema debe prevenir estados inconsistentes de datos (ej: transferencias sin balance suficiente)
- **NFR17:** El sistema debe tener 0 bugs críticos (show-stoppers) en producción durante 2 semanas de uso para adopción
- **NFR18:** Las operaciones de soft delete deben preservar integridad referencial de datos

#### Code Quality & Testing

- **NFR19:** El código frontend debe mantener >60% de cobertura de tests
- **NFR20:** El código backend debe mantener >60% de cobertura de tests
- **NFR21:** El código TypeScript debe cumplir 100% con modo strict (sin tipos `any`)
- **NFR22:** El código debe tener 0 errores de linting (ESLint en frontend, .NET Analyzer en backend)
- **NFR23:** La arquitectura Clean Architecture + CQRS debe estar documentada y validada
- **NFR24:** Los tests E2E deben cubrir flujos críticos (registro transacciones, transferencias)

#### Deployment & Operations

- **NFR25:** La aplicación debe estar desplegada y accesible 24/7 en producción
- **NFR26:** El pipeline CI/CD debe ejecutar build → test → deploy de forma automatizada
- **NFR27:** El sistema debe requerir conexión a internet activa (online-only en MVP)
- **NFR28:** La base de datos SQLite debe funcionar correctamente en producción

#### Usability & User Experience

- **NFR29:** La aplicación debe ser completamente funcional en navegadores Chrome, Edge, y Brave (versiones modernas)
- **NFR30:** La interfaz debe ser responsive y funcional en desktop (1920x1080, 1366x768), tablet (768-1024px), y mobile (375-428px)
- **NFR31:** La UI debe ser touch-friendly en dispositivos móviles y tablets
- **NFR32:** El usuario debe poder navegar completamente usando teclado (Tab, Shift+Tab, Enter, Escape)
- **NFR33:** Los elementos interactivos deben tener focus visible
- **NFR34:** Los formularios deben tener labels asociados a inputs correctamente
