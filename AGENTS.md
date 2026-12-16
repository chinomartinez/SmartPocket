# SmartPocket Agent Guide

## Repository Scope

- This is a monorepo without a workspace manager: `webapp/` is the React SPA, `backend/src/` is the .NET API, and `docs/` contains planning and technical documentation.
- The existing project guidance is in `.github/copilot-instructions.md`; read it for project-specific constraints. The focused rules in `.github/instructions/` apply to matching files, and repository skills live under `.claude/skills/`.

## Commands

Run frontend commands from `webapp/`:

```text
pnpm install
pnpm run dev
pnpm run lint
pnpm run build
pnpm test
pnpm test -- src/utils/formatters.test.ts
pnpm run test:coverage
```

- `pnpm run build` runs `tsc -b` before the Vite production build.
- Vitest uses the `node` environment, so the configured tests are for pure functions rather than browser/DOM rendering.
- Run backend commands from `backend/src/`:

```text
dotnet build SmartPocket.sln
dotnet test --solution SmartPocket.sln
dotnet run --project SmartPocket.WebApi/SmartPocket.WebApi.csproj
```

- The backend targets .NET 10. The solution includes `BuildingBlocks`, `Domain`, `Features`, `Persistence`, `WebApi`, and `SmartPocket.Tests`.
- Backend tests use xUnit v3 through Microsoft Testing Platform, configured in `backend/src/global.json`.
- Backend integration tests use SQLite in-memory (`Data Source=:memory:;Foreign Keys=True`); inspect `IntegrationTestFixture` before changing test setup.
- The API requires the `ConnectionStrings:SmartPocketContext` configuration value. The checked-in `appsettings*.json` values are empty; use local configuration/user secrets rather than committing connection strings.

## Local Integration

- `webapp/.env.development` (committed) sets `VITE_API_BASE_URL=http://localhost:5261/api`; keep this aligned with the HTTP profile in `backend/src/SmartPocket.WebApi/Properties/launchSettings.json`. It contains no secrets, so every clone or worktree works without copying env files.
- Use `webapp/.env.local` or `webapp/.env.development.local` (git-ignored) only for personal overrides; never put secrets in `.env.development`.
- Vite proxies `/api` using `VITE_API_BASE_URL`, falling back to `http://localhost:5000`; do not rely on the fallback when using the default .NET launch profile.
- The backend applies `/api` as its path base, so frontend service URLs are relative to `/api` and must match the existing REST routes.

## Local Database And Worktrees

- The connection string lives in the `SmartPocket.WebApi` user secrets (shared by every worktree): `Data Source=../../db/smartpocket_lite.db;Mode=ReadWriteCreate;Cache=Shared;Pooling=True;`. `backend/db/*.db*` is git-ignored, so each worktree has its own database.
- SQLite resolves the relative `Data Source` against the process working directory. `dotnet run --project` and `dotnet ef` both use the startup project folder as working directory, and `SmartPocket.WebApi/` and `SmartPocket.Persistence/` sit at the same depth, so `../../db/` always points to `backend/db/` of the current worktree. Running the compiled executable from another folder would point elsewhere. Production should pass an absolute path through `ConnectionStrings__SmartPocketContext`.
- The API fails at startup when the connection string is missing or empty (the checked-in `appsettings.json` defines it as `""`).
- `SmartPocketContextDesignTimeFactory` serves `dotnet ef`: it reads the same user secrets (and `ConnectionStrings__SmartPocketContext`) and shares the context configuration with the API, so no `--startup-project` is needed. Run from `backend/src/`:

```text
dotnet ef migrations list --project SmartPocket.Persistence
dotnet ef migrations add <Name> --project SmartPocket.Persistence
dotnet ef database update --project SmartPocket.Persistence
```

- Migrations are applied by hand in each worktree; nothing runs `database update` automatically.
- Enable the repository hooks once per clone: `git config core.hooksPath .githooks`. After `git worktree add`, `.githooks/post-checkout` runs `scripts/setup-worktree.ps1` (only for a new worktree, not for a normal branch checkout).
- `scripts/setup-worktree.ps1` finds the main worktree with `git worktree list --porcelain`, copies its `backend/db/smartpocket_lite.db` into the current worktree (skipped if a database already exists unless `-Force`), and runs `pnpm install` in `webapp/` (skip with `-SkipInstall`). With `sqlite3` installed (`winget install SQLite.SQLite`) the copy uses `VACUUM INTO` and is consistent even while the main API is running; without it the `.db` and `-wal` files are copied and the main API should be stopped first. Run it by hand from the worktree root:

```text
powershell -ExecutionPolicy Bypass -File scripts/setup-worktree.ps1 [-Force] [-SkipInstall]
```

## Architecture Rules

- Frontend code is feature-first under `webapp/src/features/`; shared UI belongs in `src/components/`, shared hooks in `src/hooks/`, HTTP services in `src/api/services/`, and routing in `src/router/`.
- Use named exports only, TypeScript strict mode, the `@/*` alias for cross-module imports, and no `any`. Use Zod for frontend form validation and TanStack Query for server state; do not replace query hooks with ad-hoc `useEffect` fetching.
- Keep feature boundaries: a feature must not import another feature directly. Promote shared code to `components/`, `hooks/`, or `utils/`.
- Backend features follow vertical slices under `SmartPocket.Features/{Entity}/{Operation}/` with handlers and FluentValidation; controllers map results through the existing `ToActionResult()`/ProblemDetails pipeline.
- Account balances are calculated from transaction sums, not stored as a mutable balance. Soft deletes use `IsDeleted` and global EF query filters.
- Mutations that affect balances or dashboard data must invalidate the related TanStack Query caches, including cross-feature keys such as `accounts` and `dashboard`.
- Use the existing Axios error interceptor and centralized error handling instead of creating feature-specific API error pipelines.

## Style And Safety

- Code identifiers and filenames are English; project communication and documentation are Spanish unless the surrounding file establishes another convention.
- Tailwind is v4: use `@import "tailwindcss"`, `@theme`, OKLCH theme colors, and the Vite Tailwind plugin; do not add a v3 `tailwind.config.js` or `@tailwind` directives.
- Use `cn()` for conditional Tailwind classes and keep responsive layouts mobile-first.
- Do not log tokens, passwords, headers, API keys, or sensitive payloads. Do not put secrets in source or committed environment files.

## Agent skills

### Issue tracker

Issues and specs are local markdown files under `docs/planning/<feature-slug>/`. See `docs/agents/issue-tracker.md`.

### Triage labels

The five canonical triage statuses map to `Status:` and the two category roles to `Type:` in local issue files. See `docs/agents/triage-labels.md`.

### Known debt

Problems already identified and postponed until `recurringTransactions` is merged to `main` (transactions of every source in Transacciones and the dashboard, deleted accounts or categories, a category that changes type) are listed in `docs/planning/roadmap.md`, section "Deuda conocida". Do not raise them as new findings; point to that section.

### Domain docs

Single-context: one `GLOSSARY.md` at the repo root plus `docs/adr/`. See `docs/agents/domain.md`.
