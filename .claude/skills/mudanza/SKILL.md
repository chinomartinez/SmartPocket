---
name: mudanza
description: Mudanza del historial de Gestor de Gastos a SmartPocket. Úsala cuando el usuario pida hacer la mudanza, importar un backup .mmbackup, armar una base con sus datos reales o pasarla a PROD.
---

# Mudanza desde Gestor de Gastos

Arma una base nueva de SmartPocket con el historial de un backup. Las reglas y los porqués están en `docs/planning/mudanza/spec.md`.

- **Siempre sobre una base vacía.** No se combina con datos existentes.
- **Los datos los copia el script.** No insertes ni corrijas filas a mano: se ajustan las equivalencias, o el usuario corrige el dato en Gestor de Gastos y saca otro backup.
- **Privacidad.** El repo es público: montos, comentarios y nombres reales no van en archivos versionados ni en commits. Trabajá con totales y mirá movimientos sueltos solo para resolver una duda.

## 1. Preparar

El usuario deja el `.mmbackup` en `backend/imports/`, que git ignora. Ahí también está `equivalencias.json`, con el destino de cada cuenta y categoría. Si falta, buscalo en el worktree principal.

## 2. Armar la base

Desde la raíz del worktree, en Git Bash:

```bash
base="$(cygpath -m "$PWD")/backend/db/mudanza.db"
export ConnectionStrings__SmartPocketContext="Data Source=$base"
(cd backend/src && dotnet build SmartPocket.sln && dotnet ef database update --project SmartPocket.Persistence)
python scripts/mudanza/mudar.py backend/imports/<backup>.mmbackup backend/imports/equivalencias.json "$base"
```

Si ya hay un `mudanza.db` de un ensayo anterior, detené la API y borrá ese archivo con su `-wal` y su `-shm`. La base de desarrollo, `smartpocket_lite.db`, no se toca.

- `LISTO`: los saldos, las cantidades y los totales coinciden con el backup.
- `FRENÓ`: no se escribió nada. Explicale al usuario cada problema y acordá la solución. Una cuenta o categoría nueva se agrega a `equivalencias.json`:
  - Cuenta: `mudar` (con `nombre` e `icono`), `eliminada` (con `nombre`; solo se copian sus transferencias con las mudadas) o `descartar`, para las de prueba.
  - Categoría: `mudar` (con `nombre` e `icono`) o `sistema`, para las "Otros".
  - `icono` es un código de `webapp/src/components/iconBoxes/iconMap.ts`.

## 3. Revisar en la app

Con la misma variable exportada, levantá la API y la webapp (comandos en `AGENTS.md`). En Development la API registra datos en el log: mandalo a un archivo temporal y no lo leas sin avisar.

El usuario revisa saldos, Reportes, categorías e íconos. Listo cuando la aprueba.

## 4. Pasar a PROD

Solo con el OK del usuario. Leé antes `docs/agents/servidor.md`: la base del servidor la maneja él.

1. La versión que trae los íconos nuevos tiene que estar desplegada (skill `deploy`).
2. Con la API detenida, armá de nuevo la base desde el paso 2, para que no lleve cambios hechos al revisar, y guardala en un solo archivo:
   ```bash
   sqlite3 backend/db/mudanza.db "VACUUM INTO 'backend/db/mudanza-<fecha>.db'"
   ```
3. El usuario la copia al servidor y la restaura, desde Git Bash. La copia todavía no se probó: la primera vez, seguila paso a paso.
   ```bash
   ssh celular "proot-distro login debian -- sh -c 'umask 077; cat > /root/smartpocket/backups/mudanza-<fecha>.db'" < backend/db/mudanza-<fecha>.db
   ssh -t celular restaurar mudanza-<fecha>.db
   ```
   `restaurar` guarda la base anterior y vuelve atrás si algo falla.
4. Compará con el usuario los saldos que muestra la app con los de Gestor de Gastos.

Desde que SmartPocket tiene datos reales, termina la excepción "Mientras no haya datos reales" de `docs/agents/servidor.md`.

## Si cambia el script

```bash
cd scripts/mudanza && python -m unittest
```
