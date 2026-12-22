# HomeManager

Personal web app to organize home life as a couple: chores, appointments, deadlines and reminders in one place, accessible from both PC and smartphone (PWA).

> 🇮🇹 Italian version: [README.it.md](README.it.md)

## Stack

- **Frontend:** Vue 3 + TypeScript + Vite + Pinia + Vue Router + Axios + vue-i18n
- **Backend:** ASP.NET Core Web API (.NET 10) + Entity Framework Core
- **Database:** SQLite (file stored in App Service persistent storage in production)

## Structure

```
HomeManager.slnx
├─ src/
│  ├─ HomeManager.Api/            → HTTP endpoints, auth, configuration
│  ├─ HomeManager.Domain/         → domain entities and rules
│  └─ HomeManager.Infrastructure/ → EF Core, DbContext, migrations
├─ tests/
│  └─ HomeManager.Api.Tests/      → xUnit
└─ web/                           → Vue 3 application
```

## Prerequisites

- .NET SDK 10
- Node.js 22.18+ or 24.12+

## Running in development

**API**

```powershell
dotnet run --project src/HomeManager.Api --launch-profile https
```

- API: `https://localhost:7261`
- OpenAPI (Development only): `/openapi/v1.json`
- Health check: `GET /api/health`

**Frontend**

```powershell
npm install --prefix web
npm run dev --prefix web
```

- Web: `https://localhost:5173`
- The dev server uses a self-signed certificate: accept the browser warning on first visit. Login and registration credentials therefore only travel over HTTPS.
- Calls to `/api` are forwarded to the API by the Vite proxy configured in `web/vite.config.ts`.

**Production security:** the API enables HSTS and `Secure` + `HttpOnly` + `SameSite=Lax` cookies; publish the app behind HTTPS only (for example Azure App Service or a reverse proxy with TLS) and never expose the HTTP port. Outside development the API trusts the forwarded headers sent by the TLS-terminating proxy.

**Database**

The app uses SQLite, so no database server is needed. The local development connection string lives in `src/HomeManager.Api/appsettings.Development.json`:

```
Data Source=App_Data/homemanager.dev.db
```

The database file is created automatically under `src/HomeManager.Api/App_Data/` (ignored by git) and EF Core migrations are applied on startup. `appsettings.json` contains no connection string: in production it must be provided through the `ConnectionStrings__Default` environment variable (on Azure: `Data Source=/home/data/homemanager.db`).

## Publishing and production

In production the API serves the compiled Vue app from `wwwroot` on the same origin, with SPA fallback for client-side routes (`/login`, `/houses/...`) while unknown `/api` routes stay `404`.

**Build and package**

```powershell
.\scripts\publish.ps1
```

During publish the API project runs `npm ci` (if `web/node_modules` is missing) and `npm run build`, then copies `web/dist` into the publish output. Results: `artifacts/publish/` and `artifacts/homemanager.zip`.

**Test locally in Production mode**

```powershell
.\scripts\run-production.ps1
```

Starts the published app on `https://localhost:7261` with a local SQLite database in `artifacts/data/homemanager.production.db` (override with `-ConnectionString`). Pending EF Core migrations are applied automatically on startup when `Database:ApplyMigrationsOnStartup` is `true` (the default in Production). Production cookies require HTTPS.

**Azure deployment:** the app is online on Azure (App Service F1 with a SQLite database file on persistent storage, 0 €/month, no database quota or auto-pause). The step-by-step guide — including the free-account upgrade, real deployment notes, backups and the update workflow — is in [docs/deploy-azure.md](docs/deploy-azure.md).

**Updating the online app:** apply the change locally, run tests and build, create the package with `.\scripts\publish.ps1`, then upload the new `artifacts/homemanager.zip` from Kudu **Deployments → Quick Deploy** (or with `az webapp deploy`). Pending EF Core migrations are applied automatically at the next production startup; secrets and the database stay untouched. Full steps in the deployment guide, section 7.

## API endpoints

| Method | Route | Description |
|---|---|---|
| POST | `/api/auth/register` | Create an account and sign in |
| POST | `/api/auth/login` | Sign in (HttpOnly cookie) |
| POST | `/api/auth/logout` | Sign out |
| GET | `/api/auth/me` | Current user |
| GET | `/api/houses` | Houses of the current user |
| POST | `/api/houses` | Create a house (caller becomes owner) |
| GET | `/api/houses/{id}` | House details and members |
| POST | `/api/houses/{id}/invitations` | Create an invitation (owner only) |
| POST | `/api/houses/join` | Join a house with an invitation code |
| GET | `/api/houses/{houseId}/chores` | Chores of a house |
| POST | `/api/houses/{houseId}/chores` | Create a chore (title, notes, due date, recurrence, priority) |
| GET | `/api/houses/{houseId}/chores/{choreId}` | Chore details |
| PUT | `/api/houses/{houseId}/chores/{choreId}` | Edit the fields of a chore |
| POST | `/api/houses/{houseId}/chores/{choreId}/status` | Move a chore between "to do" and "in progress" |
| POST | `/api/houses/{houseId}/chores/{choreId}/complete` | Mark a chore as done; recurring chores move to the next due date |
| DELETE | `/api/houses/{houseId}/chores/{choreId}` | Delete a chore |
| GET | `/api/houses/{houseId}/shopping-items` | Shopping list of a house (active items first) |
| POST | `/api/houses/{houseId}/shopping-items` | Add a product (name, optional quantity) |
| GET | `/api/houses/{houseId}/shopping-items/{itemId}` | Shopping item details |
| POST | `/api/houses/{houseId}/shopping-items/{itemId}/toggle` | Toggle the purchased state |
| DELETE | `/api/houses/{houseId}/shopping-items/{itemId}` | Delete a shopping item |
| DELETE | `/api/houses/{houseId}/shopping-items/purchased` | Remove all purchased items |
| GET | `/api/houses/{houseId}/finance-entries` | Income and expenses of a house (newest entry date first) |
| POST | `/api/houses/{houseId}/finance-entries` | Record an income or expense (type, amount, description, category, optional date; defaults to today) |
| GET | `/api/houses/{houseId}/finance-entries/{entryId}` | Finance entry details |
| DELETE | `/api/houses/{houseId}/finance-entries/{entryId}` | Delete a finance entry |
| GET | `/api/agenda/chores?days=7` | Chores due within N days across all houses of the current user |

### Errors

Business errors carry a stable, language-neutral code plus an English fallback:

```json
{ "code": "invitation_expired", "message": "Invitation has expired." }
```

Validation errors use `validation_failed` with a list of coded problems:

```json
{
  "code": "validation_failed",
  "message": "One or more validation errors occurred.",
  "errors": [{ "code": "email_already_used", "message": "Email 'x@y.z' is already taken." }]
}
```

The web client translates the codes; unknown codes fall back to `message`. Model validation performed by ASP.NET Core keeps the standard `errors` dictionary, whose entries are codes too (`required`, `email_invalid`, `length_invalid`).

## Development with JetBrains Rider

1. Open `HomeManager.slnx` with Rider (*File → Open*).
2. On first launch, choose the **Non-commercial use** license (free for personal projects).
3. If the Node runtime is not detected: *Settings → Languages & Frameworks → Node.js* → `C:\Program Files\nodejs\node.exe`.
4. To run the app:
   - **API**: right-click the `HomeManager.Api` project → *Run* (uses the `https` profile, port 7261).
   - **Web**: open `web/package.json` and use the arrow next to the `dev` script (port 5173).
   - To start both together: create a **Compound** run configuration including both.
5. Database: *Database* tool window → `+` → *Data Source* → **SQLite** → file `src\HomeManager.Api\App_Data\homemanager.dev.db`.
6. EF Core migrations: *Tools → EF Core* or from the terminal with `dotnet tool run dotnet-ef ...`.

## Tests

Integration tests run the real API in memory, backed by a private SQLite database, so they never touch the local development database file.

```bash
dotnet test HomeManager.slnx
```

What is covered:

- **Auth**: registration and sign-in, duplicate email, wrong password, logout, `401` for anonymous requests.
- **Houses**: created house owned by the caller, joining with an invitation code, owner-only invitations, single-use codes, `404` for outsiders.
- **Chores**: creation and validation, editing by any member, priority and workflow status, recurrence advancement on completion, completion history, ordering by due date, delete.
- **Agenda**: window filtering, overdue chores, isolation between houses, invalid `days`, authentication required.
- **Shopping list**: item creation and validation, purchased toggle and ordering, shared access for any member, clear purchased, delete, `404` for outsiders.
- **Household money**: entry creation with category and validation, date-descending ordering, shared access for any member, delete, `404` for outsiders.

## Language

The interface is available in **Italian** and **English**. The selected language is saved in `localStorage` (`homeManager.locale`) and survives reloads and sign-in.

- The IT / EN switch appears on the login and registration pages, on the dashboard and on the house management page, where it also fixes a cached preference.
- On the first visit the language is taken from the browser, falling back to English.
- Texts live in `web/src/i18n/locales/it.ts` and `web/src/i18n/locales/en.ts`; dates and numbers are formatted with `it-IT` / `en-GB` rules.
- To add a text, add the key to both locale files.

## Project status

- [x] Solution, API and frontend scaffolding
- [x] EF Core + DbContext connected to SQLite
- [x] Authentication and house management (API)
- [x] Frontend screens (login, dashboard, house, house management)
- [x] Chores
- [x] Home dashboard with overdue, today and next 7 days blocks (all / in progress)
- [x] Bilingual interface (Italian / English)
- [x] Backend integration tests
- [x] Recurrences for chores (none / daily / weekly / monthly)
- [x] Editing chores, priorities and states
- [x] Chore list with filters, search and sorting
- [x] Production build: frontend served by the API, migrations at startup, Azure deployment guide
- [x] Online deployment on Azure (App Service F1 + SQLite on persistent storage, 0 €/month)
- [x] Shared shopping list (add with optional quantity, mark as purchased, clear purchased, delete)
- [x] House sections navigation (Upcoming / Chores / Shopping / Money), dedicated house management page and smart landing after login
- [x] Household money: income and expenses with categories (default or custom), separate month, year and category filters, creator name, sorting by date or amount and monthly/yearly totals that follow the category filter
- [ ] Appointments and calendar views (postponed: phones already have a calendar)
- [x] Installable PWA (manifest, icons, cached app shell that covers the cold start)
- [ ] Notifications
- [ ] Statistics

Detailed plan, decisions and milestones: [docs/roadmap.md](docs/roadmap.md).

## Conventions

- All source code (identifiers, comments, XML docs) is written in **English**.
- Documentation is kept in two synchronized versions: `README.md` (English) and `README.it.md` (Italian).
