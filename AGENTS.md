# AGENTS.md

Guidelines for AI agents and contributors working on this repository.

## Language conventions

- All source code — identifiers, comments, XML documentation, log messages — MUST be written in **English**.
- Documentation files (`README.md` and any other explanatory `.md`) are kept in two synchronized versions:
  - `README.md` → English
  - `README.it.md` → Italian
  - `docs/roadmap.md` → English
  - `docs/roadmap.it.md` → Italian
- When one version changes, update the other in the same change.

## Stack

- Frontend: Vue 3 + TypeScript + Vite + Pinia + Vue Router + Axios (`web/`)
- Backend: ASP.NET Core Web API (.NET 10) (`src/HomeManager.Api`)
- Data: EF Core 10 + SQL Server (`src/HomeManager.Infrastructure`)
- Tests: xUnit (`tests/HomeManager.Api.Tests`)

## Repository rules

- The solution file is `HomeManager.slnx` (SLNX format, default in .NET 10).
- Git operations (commit, branch, remote, config) are handled by the human owner: **never commit or push**. Read-only inspection (`git status`, `git log`, `git diff`) is allowed.
- The project plan, decisions and milestone status live in `docs/roadmap.md` and `docs/roadmap.it.md`; keep the status table up to date.
- Database connection string: `ConnectionStrings:Default` in `src/HomeManager.Api/appsettings.json` (local instance `localhost\SQLEXPRESS`).

## Commit conventions

- Commit messages are written in **English** and follow [Conventional Commits](https://www.conventionalcommits.org/): `<type>(<scope>): <summary>`, with the scope optional (for example `api`, `web`, `chores`, `agenda`).
- Common types: `feat`, `fix`, `refactor`, `test`, `docs`, `chore`, `perf`, `ci`, `build`.
- Summary line: imperative mood, lowercase, no trailing period, at most 72 characters (ideally 50). Leave one blank line, then a body wrapped at 72 characters describing what changed and why.
- Commit after each vertical slice (backend, frontend, tests and docs together) once `dotnet test HomeManager.slnx` and the web build pass.
- EF Core migrations belong to the same commit as the model change that generated them.

Examples:

- `feat(chores): allow editing an existing chore`
- `fix(agenda): ignore archived chores`
- `chore: update dependencies`

## Commands

- Build: `dotnet build HomeManager.slnx`
- Run API: `dotnet run --project src/HomeManager.Api --launch-profile https`
- Run web: `npm run dev --prefix web`
- EF Core: `dotnet tool run dotnet-ef ...` (local tool manifest)
