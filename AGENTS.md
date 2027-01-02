# Guía para agentes de SmartPocket

## Alcance del repositorio

- Es un monorepo sin gestor de workspaces: `webapp/` es la SPA de React, `backend/src/` es la API de .NET y `docs/` tiene la documentación de planificación y técnica.
- La guía del proyecto está en `.github/copilot-instructions.md`: leela para las restricciones propias del proyecto. Las reglas de `.github/instructions/` se aplican a los archivos que coinciden, y las skills del repositorio están en `.claude/skills/`.

## Comandos

Los comandos del frontend se corren desde `webapp/`:

```text
pnpm install
pnpm run dev
pnpm run lint
pnpm run build
pnpm test
pnpm test -- src/utils/formatters.test.ts
pnpm run test:coverage
```

- `pnpm run build` corre `tsc -b` antes del build de producción de Vite.
- Vitest usa el entorno `node`: los tests configurados son de funciones puras, no de renderizado en el navegador ni del DOM.
- Los comandos del backend se corren desde `backend/src/`:

```text
dotnet build SmartPocket.sln
dotnet test --solution SmartPocket.sln
dotnet run --project SmartPocket.WebApi/SmartPocket.WebApi.csproj
```

- El backend usa .NET 10. La solución incluye `BuildingBlocks`, `Domain`, `Features`, `Persistence`, `WebApi` y `SmartPocket.Tests`.
- Los tests del backend usan xUnit v3 con Microsoft Testing Platform, configurado en `backend/src/global.json`.
- Los tests de integración del backend usan SQLite en memoria (`Data Source=:memory:;Foreign Keys=True`). Revisá `IntegrationTestFixture` antes de cambiar la preparación de los tests.
- La API necesita el valor de configuración `ConnectionStrings:SmartPocketContext`. Los `appsettings*.json` del repo lo tienen vacío: usá la configuración local o los user secrets, y no subas connection strings.

## Integración local

- `webapp/.env.development` (está en el repo) define `VITE_API_BASE_URL=http://localhost:5261/api`. Mantenelo igual al perfil HTTP de `backend/src/SmartPocket.WebApi/Properties/launchSettings.json`. No tiene secretos, así que cualquier clon o worktree funciona sin copiar archivos env.
- Usá `webapp/.env.local` o `webapp/.env.development.local` (ignorados por git) solo para cambios personales. Nunca pongas secretos en `.env.development`.
- Vite redirige `/api` a `VITE_API_BASE_URL` y, si no está, a `http://localhost:5000`. No dependas de ese valor por defecto cuando usás el perfil de arranque de .NET.
- El backend responde solo bajo `/api`: las URLs de los services del frontend son relativas a `/api` y tienen que coincidir con las rutas REST existentes.
- En producción la API entrega la webapp compilada, que va en la carpeta `wwwroot` de la publicación, y `webapp/.env.production` usa `/api`. En desarrollo no hay `wwwroot`: la webapp la sirve Vite.

## Base de datos local y worktrees

- La connection string está en los user secrets de `SmartPocket.WebApi`, compartidos por todos los worktrees: `Data Source=../../db/smartpocket_lite.db;Mode=ReadWriteCreate;Cache=Shared;Pooling=True;`. `backend/db/*.db*` está ignorado por git, así que cada worktree tiene su propia base. Puede tener datos reales del usuario (skill `mudanza`): no los pongas en archivos versionados ni en commits.
- SQLite resuelve el `Data Source` relativo contra la carpeta de trabajo del proceso. `dotnet run --project` y `dotnet ef` usan como carpeta de trabajo la del proyecto de arranque, y `SmartPocket.WebApi/` y `SmartPocket.Persistence/` están al mismo nivel, así que `../../db/` siempre apunta a `backend/db/` del worktree actual. Correr el ejecutable compilado desde otra carpeta apuntaría a otro lado. En producción hay que pasar una ruta absoluta con `ConnectionStrings__SmartPocketContext`.
- La API falla al arrancar si la connection string no está o está vacía (el `appsettings.json` del repo la define como `""`).
- `SmartPocketContextDesignTimeFactory` es para `dotnet ef`: lee los mismos user secrets (y `ConnectionStrings__SmartPocketContext`) y comparte la configuración del contexto con la API, así que no hace falta `--startup-project`. Se corre desde `backend/src/`:

```text
dotnet ef migrations list --project SmartPocket.Persistence
dotnet ef migrations add <Name> --project SmartPocket.Persistence
dotnet ef database update --project SmartPocket.Persistence
```

- Las migraciones se aplican a mano en cada worktree: nada corre `database update` automáticamente.
- Los hooks del repositorio se activan una vez por clon: `git config core.hooksPath .githooks`. Después de `git worktree add`, `.githooks/post-checkout` corre `scripts/setup-worktree.ps1` (solo para un worktree nuevo, no en un checkout normal de rama).
- `scripts/setup-worktree.ps1` busca el worktree principal con `git worktree list --porcelain`, copia su `backend/db/smartpocket_lite.db` al worktree actual (no lo hace si ya hay una base, salvo con `-Force`) y corre `pnpm install` en `webapp/` (se saltea con `-SkipInstall`). Con `sqlite3` instalado (`winget install SQLite.SQLite`), la copia usa `VACUUM INTO` y es consistente aunque la API principal esté corriendo. Sin `sqlite3` se copian los archivos `.db` y `-wal`, y hay que detener antes la API principal. Para correrlo a mano, desde la raíz del worktree:

```text
powershell -ExecutionPolicy Bypass -File scripts/setup-worktree.ps1 [-Force] [-SkipInstall]
```

## Reglas de arquitectura

- El frontend se organiza por feature en `webapp/src/features/`. La UI compartida va en `src/components/`, los hooks compartidos en `src/hooks/`, los services HTTP en `src/api/services/` y el ruteo en `src/router/`.
- Usá solo exports con nombre, TypeScript en modo strict, el alias `@/*` para importar entre módulos y nunca `any`. Usá Zod para validar los formularios del frontend y TanStack Query para el estado del servidor. No reemplaces los query hooks con fetch sueltos en `useEffect`.
- Respetá los límites entre features. Una feature de dominio no importa otra feature: el código compartido se mueve a `components/`, `hooks/` o `utils/`. Una feature de composición reúne partes de otras en una pantalla, sin entidad propia, y puede importar componentes de las de dominio, pero no sus schemas, helpers ni hooks. Ninguna feature importa de una de composición. Hoy la única es `dashboard`; sumar otra lo decide el usuario. ESLint lo controla con `COMPOSITION_FEATURES` en `webapp/eslint.config.js`.
- Las features del backend son slices verticales en `SmartPocket.Features/{Entity}/{Operation}/`, con handlers y FluentValidation. Los controllers devuelven los resultados con el pipeline existente de `ToActionResult()` y ProblemDetails.
- Los saldos de las cuentas se calculan sumando las transacciones; no se guardan como un saldo que se modifica. Los soft deletes usan `IsDeleted` y filtros globales de EF.
- Las mutaciones que afectan saldos o datos del dashboard tienen que invalidar las cachés de TanStack Query relacionadas, también las de otras features, como `accounts` y `dashboard`.
- Usá el interceptor de errores de Axios y el manejo centralizado de errores; no crees un manejo de errores de la API propio de una feature.

## Estilo y seguridad

- Los identificadores del código y los nombres de archivo van en inglés. La comunicación y la documentación del proyecto van en español, salvo que el archivo ya use otra convención.
- Tailwind es v4: usá `@import "tailwindcss"`, `@theme`, colores del tema en OKLCH y el plugin de Tailwind para Vite. No agregues un `tailwind.config.js` de la v3 ni directivas `@tailwind`.
- Usá `cn()` para las clases condicionales de Tailwind y mantené los layouts responsive pensados primero para mobile.
- No registres en logs tokens, contraseñas, headers, API keys ni datos sensibles. No pongas secretos en el código ni en archivos de entorno que se suben al repo.

## Servidor

Antes de conectarte al servidor o de cambiar algo en él, leé `docs/agents/servidor.md`. Los niveles son:

1. **Libre:** mirar estado, recursos y logs de la app, sin cambiar nada.
2. **Con el OK del usuario cada vez:** instalar, copiar, publicar, iniciar o detener procesos, migrar, configurar y borrar. Lo que no figura en ningún nivel va acá.
3. **Nunca, lo hace el usuario:** exponer algo a internet, cambiar accesos, ver secretos, leer o tocar la base real y sus backups, rootear, y tocar archivos ajenos a SmartPocket.

Usá solo bases de prueba. Si un permiso se rechaza, no busques otro camino para hacer lo mismo.

Si el usuario pregunta cómo entrar al celular desde la PC: con Tailscale conectado en la PC, correr `ssh celular` en PowerShell, con la contraseña de su clave. Para entrar a Debian, `proot-distro login debian`. `sshd` arranca con el celular: si no conecta, puede faltar el primer desbloqueo después de un reinicio. El atajo `celular` está en `~/.ssh/config` de su PC y es del usuario: la IA usa su propia clave, limitada (ver `docs/agents/servidor.md`).

## Deuda conocida

Los problemas ya identificados, con su estado y las decisiones tomadas, están en `docs/planning/roadmap.md`, sección "Deuda conocida". No los presentes como hallazgos nuevos: remití a esa sección.

## Agent skills

### Issue tracker

Issues and specs are local markdown files under `docs/planning/<feature-slug>/`. See `docs/agents/issue-tracker.md`.

### Triage labels

The five canonical triage statuses map to `Status:` and the two category roles to `Type:` in local issue files. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `GLOSSARY.md` at the repo root plus `docs/adr/`. See `docs/agents/domain.md`.
