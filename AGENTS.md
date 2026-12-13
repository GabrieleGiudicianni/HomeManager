# AGENTS.md

Guidelines for AI agents and contributors working on this repository.

## Language conventions

- All source code — identifiers, comments, XML documentation, log messages — MUST be written in **English**.
- Documentation files (`README.md` and any other explanatory `.md`) are kept in two synchronized versions:
  - `README.md` → English
  - `README.it.md` → Italian
- When one version changes, update the other in the same change.

## Stack

- Frontend: Vue 3 + TypeScript + Vite + Pinia + Vue Router + Axios (`web/`)
- Backend: ASP.NET Core Web API (.NET 10) (`src/HomeManager.Api`)
- Data: EF Core 10 + SQL Server (`src/HomeManager.Infrastructure`)
- Tests: xUnit (`tests/HomeManager.Api.Tests`)

## Repository rules

- The solution file is `HomeManager.slnx` (SLNX format, default in .NET 10).
- Git operations (commit, branch, remote, config) are handled by the human owner: **do not run git commands**.
- Database connection string: `ConnectionStrings:Default` in `src/HomeManager.Api/appsettings.json` (local instance `localhost\SQLEXPRESS`).

## Commands

- Build: `dotnet build HomeManager.slnx`
- Run API: `dotnet run --project src/HomeManager.Api --launch-profile https`
- Run web: `npm run dev --prefix web`
- EF Core: `dotnet tool run dotnet-ef ...` (local tool manifest)
