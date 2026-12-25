# Deploying HomeManager on Azure (free tier)

> 🇮🇹 Italian version: [deploy-azure.it.md](deploy-azure.it.md)

This guide deploys HomeManager to **Azure App Service F1** (Linux, .NET 10, always-free tier). The API serves the compiled Vue app and keeps a **SQLite** database file in the App Service persistent storage (`/home/data/homemanager.db`), so frontend, API and data live on one HTTPS origin and one always-free service. Target cost: **0 €/month**, with no database quota and no auto-pause.

## Free account: upgrade to Pay-As-You-Go

An **Azure free account** gives a credit that expires after 30 days. When the credit expires the subscription and its resources are disabled unless you upgrade. **App Service F1** is always-free, so upgrade the subscription to **Pay-As-You-Go** within the 30 days (choose the **Basic – Included** support plan) to keep the app online after the trial period. Stay on the **F1 Free** plan and the bill remains at 0 €.

Before going live, also create a **budget alert** (Cost Management + Billing → Budgets, amount 1 €, email alert): it is free and only notifies you if something starts costing money.

## Production configuration

The repository contains no secrets: settings are supplied as App Service application settings (in the current portal UI: **Settings → Environment variables**).

| Setting | Value | Notes |
|---|---|---|
| `ConnectionStrings__Default` | `Data Source=/home/data/homemanager.db` | required: SQLite file in the persistent App Service storage |
| `SCM_DO_BUILD_DURING_DEPLOYMENT` | `false` | required for zip deploy: the package is already published and must not be built by Oryx |
| `Database__ApplyMigrationsOnStartup` | `true` | already set in `appsettings.Production.json`; EF Core migrations run at startup |
| `DataProtection__KeysPath` | `/home/DataProtection-Keys` | optional: on App Service the app detects `WEBSITE_INSTANCE_ID` and uses `$HOME/DataProtection-Keys` automatically, so sign-in cookies survive restarts and deployments |

The app creates `/home/data` automatically if it does not exist. `/home` is persistent App Service storage (1 GB included in F1): restarts and zip deployments replace `/home/site/wwwroot` but leave `/home/data` untouched. Deleting or recreating the Web App deletes the database file, so keep a backup (see below). There is no database server, login or password.

## 1. Resource group

Azure portal → **Resource groups** → **Create**. For example `rg-homemanager`. The resource group location is only metadata.

## 2. App Service (F1)

1. Create a **Web App** (Azure portal → **Create a resource** → **Web App** → **Create**):
   - **Publish**: Code
   - **Runtime stack**: .NET 10 (Linux)
   - **Region**: choose a region with available F1 quota. If creation fails with *Current Limit (F1 App Service instances): 0*, select another region (for example **West Europe** or **Italy North**).
   - **App Service Plan**: create a new plan with the **F1 Free** tier (for example `ASP-rghomemanager-...`)
   - **Database**: leave empty / **No**
   - **Application Insights**: **Not enabled**
2. After creation, copy the real public URL from **Overview → Default domain**. If **Secure unique default hostname** is enabled, the URL is not `https://<name>.azurewebsites.net` but contains a unique suffix, for example `https://homemanager-<hash>.<region>-01.azurewebsites.net`. Always share and bookmark that URL.
3. In **Settings → Configuration → General settings**:
   - **HTTPS Only**: **On**
   - **Startup Command**: optional on Linux .NET App Service (the entry point is detected automatically). If the field is missing or empty, leave it as is; if needed, use `dotnet HomeManager.Api.dll`.
   - **Save**
4. In **Settings → Environment variables** (the current name of *Application settings*) add:
   - `ConnectionStrings__Default` = `Data Source=/home/data/homemanager.db`
   - `SCM_DO_BUILD_DURING_DEPLOYMENT` = `false`
   **Apply / Save** (the app restarts).
5. To confirm the free plan, open the **App Service plan** resource (`ASP-...`) from the resource group → **Overview** shows **Pricing tier: Free** (or **Settings → Scale up** shows Free F1).
6. Logs: **Monitoring → Log stream** shows startup output and migration results.

## 3. Publish and deploy

From the repository root:

```powershell
.\scripts\publish.ps1
```

The script builds the Vue frontend, publishes the API with the frontend copied into `wwwroot` and creates `artifacts/homemanager.zip`.

**Option A — Kudu Quick Deploy (portal, works on Linux App Service)**:

1. Open the Web App → **Development Tools → Advanced Tools** → **Go** (or open `https://<webapp-name>-<hash>.scm.<region>-01.azurewebsites.net`).
2. Open **Deployments → Quick Deploy** (or **New Deployment**). The classic `/ZipDeployUI` page does **not** exist on Linux App Service; use Quick Deploy in the new Kudu UI.
3. Drag `artifacts/homemanager.zip` onto the page (or **Browse Files**) and wait for the deployment to finish; **History** shows the outcome.
4. Because `SCM_DO_BUILD_DURING_DEPLOYMENT=false` is set, the **Building** step is skipped. Without it, Oryx tries to build the already-published zip and fails with *"Couldn't detect a version for the platform 'dotnet'"*.

**Option B — Azure CLI** (from the repository root):

```powershell
az login
az webapp deploy --resource-group rg-homemanager --name <webapp-name> --src-path artifacts/homemanager.zip --type zip
```

On the first start the API creates the SQLite file if needed, applies pending EF Core migrations, then serves the app at the **Default domain** URL from step 2.2.

## 4. First checks

- Open the URL from **Overview → Default domain**: the login page appears over HTTPS. The first request can take 20–30 seconds (F1 cold start).
- `GET /api/health` returns `{"status":"ok", ...}`.
- Register the two real accounts, create the house or join it with the invitation code.
- Sign in from both the PC and the smartphone. On iPhone open the URL in **Safari** → Share → **Add to Home Screen**: the PWA is installed with its own icon and opens standalone. After the first visit the service worker caches the app shell, so later cold starts show the app and a startup notice instead of a blank page while the API wakes up.

## 5. Free tier behavior, costs, monitoring and backups

- **App Service F1**: no Always On. After about 20 minutes without traffic the app is unloaded; the first request then waits for a cold start (tens of seconds). Limits: 60 CPU minutes/day, 1 GB RAM, 1 GB storage, no custom domain/TLS and no SLA. When the daily CPU quota ends, the app stops until the next day (no charge).
- **SQLite database**: the file lives in `/home/data/homemanager.db` and has no monthly vCore quota, no auto-pause and no database cost. App Service F1 runs a single instance, so SQLite concurrency is not an issue for a household app. At startup the app explicitly sets `PRAGMA journal_mode=DELETE` (rollback journal): `/home` is network storage, where WAL mode is discouraged, and the single database file stays self-contained without `-wal`/`-shm` sidecars. The database file is small (a few hundred KB).
- **Monitoring**:
  - App Service → **Metrics** → **CPU Time**.
  - **Cost Management + Billing → Cost analysis**: must show **0.00 €** on `rg-homemanager`.
  - **Cost Management + Billing → Budgets**: create a 1 € monthly budget with an email alert.
- **Backup**: the database file is not in git and is not included in deployment packages. Because SQLite runs in rollback-journal mode, the main file contains all committed data and there is no `-wal` sidecar to download. To back it up, stop the Web App (so the copy is consistent), open **Development Tools → Advanced Tools** → Kudu and download `/home/data/homemanager.db` (File Manager/Debug console or the Kudu VFS endpoint `/api/vfs/home/data/homemanager.db` with your deployment credentials), then start the Web App again. If `homemanager.db-wal` and `homemanager.db-shm` files exist from an older version, the first startup of this version rolls them into the main file; otherwise download them too while the app is stopped. To restore, stop the app, upload the file back to `/home/data/homemanager.db`, remove any stale `-wal`/`-shm` files, and start it again.
- **No custom domain** on F1: the app uses the Azure Default domain URL.

## 6. Updating the deployed app

1. Implement the change locally, then run the tests and build:
   ```powershell
   dotnet test HomeManager.slnx
   npm run build --prefix web
   ```
2. If the change touches the database schema, add an EF Core migration (it is included in the publish output and applied automatically at the next production startup):
   ```powershell
   dotnet tool run dotnet-ef migrations add <MigrationName> --project src/HomeManager.Infrastructure --startup-project src/HomeManager.Api
   ```
3. Create the new package:
   ```powershell
   .\scripts\publish.ps1
   ```
4. Deploy `artifacts/homemanager.zip` again with **Quick Deploy** (or `az webapp deploy`). App Service restarts the app; there is a short downtime while it restarts, acceptable for a household app. The SQLite database in `/home/data` and the App Service settings stay untouched.
5. Verify `/api/health`, sign in and test the change. If the browser still shows the previous frontend, force a refresh (`Ctrl+F5`). The installed PWA keeps the previous cached shell until every tab/app instance is closed: close it from the app switcher and reopen it to load the new version.
6. To roll back, publish from the previous commit and deploy that zip. Write migrations so they stay compatible with the previous version during the same deploy (avoid dropping columns still used by the old code).

Secrets stay in Azure Environment variables and are never committed.

## 7. One-time switch from Azure SQL to SQLite

The app was first deployed with Azure SQL free tier and later moved to SQLite because the free vCore quota was too tight for normal daily use (each wake-up costs about 600 vCore-seconds for the 15-minute auto-pause tail). Data in Azure SQL was trial data and was not migrated:

1. In **Settings → Environment variables**, change `ConnectionStrings__Default` to `Data Source=/home/data/homemanager.db`.
2. Immediately deploy the new `artifacts/homemanager.zip` built from the SQLite version (the app restarts; expect a brief downtime while the old version is replaced).
3. Verify `/api/health`, register the accounts again and recreate the house.
4. Delete the Azure SQL database and SQL server from `rg-homemanager` (for example `HomeManager` and `homemanager-sql-gabry`) so no unused resources remain. Confirm **Cost analysis** still shows 0.00 €.

## Troubleshooting

- **500.30 / startup error**: check that `ConnectionStrings__Default` is exactly `Data Source=/home/data/homemanager.db` and inspect the **Log stream**.
- **First request slow or timing out**: cold start of the F1 app. Wait a few seconds and retry.
- **Login does not stick**: make sure the app is opened via `https://` (HTTPS Only on) and with the exact Default domain URL. Without `WEBSITE_INSTANCE_ID` (for example when self-hosting outside Azure), set `DataProtection__KeysPath` to a persistent directory.
- **Migrations not applied**: confirm the environment is `Production` and `Database__ApplyMigrationsOnStartup` is not set to `false`.
- **Data lost after a redeploy**: check that the connection string points to `/home/data/...` (persistent) and not to a path inside `/home/site/wwwroot` or the temporary filesystem; `/home/data` survives deployments and restarts.
- **Creation fails with `Current Limit (F1 App Service instances): 0`**: the subscription has no F1 quota in that region; create the Web App in another region.
- **Deploy fails with "Couldn't detect a version for the platform 'dotnet'"**: Oryx tried to build the prebuilt zip; set `SCM_DO_BUILD_DURING_DEPLOYMENT=false` in Environment variables and deploy again.
- **`/ZipDeployUI` returns 404**: on Linux App Service use **Deployments → Quick Deploy** in Kudu or `az webapp deploy`.
- **Site not found / DNS error**: copy the URL from **Overview → Default domain** instead of typing it; the unique hostname contains a hash.
- **Subscription disabled after 30 days**: the Azure free account credit expired; upgrade to Pay-As-You-Go (Basic support plan) to re-enable the resources and keep the always-free tier.
- **First visit after installing the PWA is still slow**: the service worker only takes control after the first successful visit; from the second visit the cached shell covers the cold start.
- **The PWA still shows the old version after a deployment**: the service worker keeps the previous shell until all tabs/app instances are closed. Close and reopen the app (or force refresh on PC); on the next launch the new worker activates and loads the new version.
