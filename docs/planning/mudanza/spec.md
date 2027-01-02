# Mudanza desde Gestor de Gastos

Type: enhancement
Status: ready-for-agent

> Fase 3.9 de `docs/planning/roadmap.md` (FR38 y FR39). Sin tickets, por decisión del usuario: alcanza con esta spec.
> El repo es público: acá no van montos, comentarios ni nombres de cuentas o categorías reales.

## Problema

El usuario lleva su historial desde 2022 en Gestor de Gastos. Si SmartPocket arranca vacía, pierde esa historia y Reportes no tiene con qué comparar durante meses.

## Solución

Una **mudanza**: a partir de un backup de Gestor de Gastos se arma una base nueva de SmartPocket con todo el historial. No es una sincronización ni una función de la app, y el backend no cambia.

La hace la IA con una skill del repo, a pedido del usuario. El criterio es de la IA y del usuario; los datos los copia un script, que da siempre el mismo resultado.

## Cómo se usa

1. **Ensayos en la PC**, las veces que haga falta. Se arma la base, el usuario la revisa en la app y se ajusta. Si lo pide, la base armada también reemplaza la de desarrollo, para trabajar con datos reales.
2. **Mudanza de prueba a PROD**, para unas dos semanas de uso real. El usuario sigue cargando todo en Gestor de Gastos, que es la fuente de verdad.
3. **Corte**: con un backup nuevo se arma todo otra vez y se reemplaza la base de PROD. Desde ese día se usa solo SmartPocket.

Reglas:

- **Siempre sobre una base vacía.** Nunca se combina con datos existentes.
- **Lo cargado en SmartPocket antes del corte se descarta**, incluidas tarjetas y reglas recurrentes.
- **Después del corte no se repite.** Un error que aparezca más tarde se corrige puntualmente.

## Piezas

| Pieza | Dónde | En git |
|---|---|---|
| Skill `mudanza`: los pasos | `.claude/skills/mudanza/SKILL.md` | Sí |
| Script, en Python y sin dependencias | `scripts/mudanza/` | Sí |
| Íconos nuevos | `webapp/src/components/iconBoxes/iconMap.ts` | Sí |
| Equivalencias de cuentas y categorías | `backend/imports/equivalencias.json` | No |
| Backup | `backend/imports/*.mmbackup` | No |
| Base armada | `backend/db/mudanza.db` | No |

Lo que no está en git se pierde al borrar el worktree. Antes de borrarlo, copiar `backend/imports/` al worktree principal.

## Origen

El `.mmbackup` es un ZIP con 8 bytes antes del contenido. Adentro está `MyFinance.db`, en SQLite.

- Los montos son enteros en centavos, siempre positivos. El signo sale de `type`.
- La cuenta y la categoría de cada movimiento están en `sync_link`, no en `transaction` ni en `transfer`.
- Se ignora todo lo que tenga `isRemoved = 1`, también los vínculos. De las cuentas eliminadas solo se usan sus transferencias con las que se mudan.
- No se leen las tablas de usuario ni de sincronización: pueden tener credenciales.

## Qué se copia

**Cuentas.** Cada cuenta del backup tiene un destino en las equivalencias:

- **Mudar:** las 4 que se usan. `IncludeInBalanceGlobal` es lo contrario de `ignoreInBalance`, y la que tiene el id `main` es la principal. El saldo inicial es 0: el saldo sale de los movimientos.
- **Eliminada:** no se copia, ni tampoco sus movimientos. Sus transferencias con una cuenta que se muda sí, porque sin ellas el saldo no cierra. Cada una entra como una transacción manual de la cuenta mudada, en la categoría nueva "Transferencias entre cuentas" (una de gasto y otra de ingreso), con la descripción "Transferencia a … (cuenta eliminada): …". Suman en Reportes: el usuario lo prefirió para poder verlas en Transacciones.
- **Descartar:** las de prueba, con sus movimientos.

**Categorías.** Todas las activas, con su nombre, su color y su orden; el ícono sale de las equivalencias. Las dos "Otros" van a las categorías del sistema que ya trae SmartPocket.

**Transacciones.** Entran como manuales, con su fecha, monto en la moneda de la cuenta y comentario. Las que no tienen categoría entran como ajuste de sistema, con su fecha original: cuentan para el saldo y no para Reportes. Si es la primera de la cuenta, es su saldo inicial.

**Pagos de tarjeta.** Quedan como gastos en su categoría. No se convierten en pagos de resumen: habría que inventar tarjetas y resúmenes.

**Transferencias.** Cada una crea la transferencia y sus dos transacciones, igual que la app.

**Fecha de creación.** Se conserva la del backup.

**Afuera:** pagos recurrentes (el usuario los carga a mano), recordatorios, cotizaciones, límites por categoría y lo eliminado.

## Cuándo frena

El script no adivina. Si pasa algo de esto, no deja una base armada y dice qué encontró:

- Una cuenta o categoría que no está en las equivalencias.
- Un movimiento sin cuenta, con más de una, o sin monto en la moneda de la cuenta.
- Una transferencia entre una cuenta que se muda y una descartada, o entre monedas distintas.
- Una moneda que SmartPocket no tiene.
- Una descripción más larga que lo que acepta la app.
- Una base de destino con datos.

La IA lo consulta con el usuario, ajusta las equivalencias o el usuario corrige el dato en Gestor de Gastos, y se arma de nuevo.

## Verificación

Al terminar se compara la base armada con el backup:

- **Saldos:** cada cuenta mudada coincide al centavo con el saldo que guarda Gestor de Gastos.
- **Cantidades:** transacciones, ajustes y transferencias esperados contra copiados.
- **Totales por categoría y por año.**
- **Base sana:** `integrity_check` y `foreign_key_check`.

Después la revisa el usuario en la app: saldos, Reportes, categorías e íconos.

## Pasos de la skill

1. El usuario deja el backup nuevo en `backend/imports/`.
2. Revisar qué cambió: cuentas y categorías nuevas, movimientos sin categoría. Consultar lo dudoso.
3. Crear `backend/db/mudanza.db` vacía con las migraciones, pasando la ruta absoluta en `ConnectionStrings__SmartPocketContext`. Este paso no toca la base de desarrollo.
4. Correr el script y mostrar la verificación.
5. Levantar la app con esa base, para que el usuario la revise.
6. Si el usuario lo pide, reemplazar la base de desarrollo, `backend/db/smartpocket_lite.db`, guardando antes una copia.
7. Para PROD, con la versión que trae los íconos nuevos ya desplegada, la IA, con el OK del usuario, copia la base a la carpeta `backups/` del servidor y corre `restaurar <copia>`. Ese comando ya guarda la base anterior, aplica las migraciones que falten y vuelve atrás si algo falla.

## Opciones descartadas

- **Fusionar las cuentas eliminadas con la principal.** Le agregaba movimientos que no eran suyos.
- **Crear la cuenta con `IsDeleted = 1`.** La app esconde lo eliminado: la transferencia no aparece en Transferencias y a Transacciones le falta la otra cuenta. Habría que cambiar varias consultas.

## Privacidad

- `docs/agents/servidor.md` dice que la IA trabaja solo con bases de prueba. La mudanza es una excepción pedida por el usuario, y vale solo en la PC, para el backup, la base armada y la de desarrollo. Los worktrees nuevos copian la de desarrollo, así que también tienen esos datos. La base del servidor sigue fuera de su alcance.
- La IA trabaja con totales y nombres. Mira movimientos sueltos solo para resolver una duda.

## Pruebas

Tests del script con un backup chico inventado, con `unittest`: una cuenta mudada, una eliminada y una descartada, un movimiento sin categoría, una transferencia y cada caso en que frena. No se usan datos reales.

## Hecho cuando

- El usuario revisó en la PC una base armada con su backup y la aprobó.
- Esa base corre en PROD.

El corte es posterior y repite el mismo procedimiento.
