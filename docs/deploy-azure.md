# Deploying HomeManager on Azure (free tier)

> 🇮🇹 Italian version: [deploy-azure.it.md](deploy-azure.it.md)

This guide deploys HomeManager to **Azure App Service F1** (Linux, .NET 10, always-free tier) with an **Azure SQL Database free tier** (Auto-pause). The API also serves the compiled Vue app, so the whole app lives on one HTTPS origin. Target cost: **0 €/month** within the free limits.

## Production configuration

The repository contains no secrets: connection strings and keys are supplied as App Service application settings (environment variables).

| Setting | Value | Notes |
|---|---|---|
| `ConnectionStrings__Default` | connection string below | required |
| `Database__ApplyMigrationsOnStartup` | `true` | already set in `appsettings.Production.json`; EF Core migrations run at startup |
| `DataProtection__KeysPath` | `/home/DataProtection-Keys` | optional: on App Service the app detects `WEBSITE_INSTANCE_ID` and uses `$HOME/DataProtection-Keys` automatically, so sign-in cookies survive restarts and deployments |

Connection string template (fill in server, login and password):

```
Server=tcp:<server-name>.database.windows.net,1433;Initial Catalog=HomeManager;Persist Security Info=False;User ID=<login>;Password=<password>;MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;
```

The API retries transient SQL errors (up to 5 attempts with exponential backoff) and uses a 60-second command timeout, so the first request after Azure SQL auto-pause has time to wake the database.

## 1. Resource group

Azure portal → **Resource groups** → **Create**. For example `rg-homemanager` in *West Europe* (or the closest region).

## 2. Azure SQL Database (free tier)

1. Create a **SQL database** in the same resource group.
2. **Server**: create a new server (for example `homemanager-sql`), same region, **SQL authentication** with an admin login and a strong password. Store them safely.
3. **Database**: name `HomeManager`.
4. **Compute + storage**: choose the **Free** offer (serverless, 100,000 vCore-seconds/month, 32 GB, up to 10 databases). Keep the **Auto-pause** behavior when the monthly free amount is exhausted — this is what guarantees **no charges**; if you choose to continue instead, you pay for the overage.
5. After creation, open the SQL **server** → **Networking** → **Firewall**:
   - set **Allow Azure services and resources to access this server** to **Yes** (lets App Service connect);
   - optionally add your own client IP if you want to inspect the database with SSMS / Rider.
6. In the database **Overview** you should see **Free monthly vCore amount**. From there you can monitor the remaining vCore-seconds (metrics `Free amount consumed` / `Free amount remaining`).

## 3. App Service (F1)

1. Create a **Web App**:
   - **Publish**: Code
   - **Runtime stack**: .NET 10 (Linux)
   - **Region**: same as the SQL server
   - **App Service Plan**: create a new plan with the **F1 Free** tier
2. In **Configuration → General settings**:
   - **HTTPS Only**: On
   - **Startup Command**: `dotnet HomeManager.Api.dll` (use it if App Service does not detect the entry point automatically)
3. In **Configuration → Application settings** add `ConnectionStrings__Default` with the connection string above. Save (the app restarts).
4. Logs: **Monitoring → Log stream** shows startup output, including migration results and SQL wake-up retries.

## 4. Publish and deploy

From the repository root:

```powershell
.\scripts\publish.ps1
```

The script builds the Vue frontend, publishes the API with the frontend copied into `wwwroot` and creates `artifacts/homemanager.zip`.

**Option A — Azure CLI** (from the repository root):

```powershell
az webapp deploy --resource-group rg-homemanager --name <webapp-name> --src-path artifacts/homemanager.zip --type zip
```

**Option B — Azure portal**:

1. Open the Web App → **Advanced Tools** → **Go** (Kudu).
2. Open **Zip Push Deploy** (`https://<webapp-name>.scm.azurewebsites.net/ZipDeployUI`).
3. Drag `artifacts/homemanager.zip` onto the page and wait for the deployment to finish.

On the first start the API applies pending EF Core migrations (with retries while SQL wakes up), then serves the app at `https://<webapp-name>.azurewebsites.net`.

## 5. First checks

- Open `https://<webapp-name>.azurewebsites.net`: the login page appears over HTTPS.
- `GET /api/health` returns `{"status":"ok", ...}`.
- Register the two real accounts, create the house or join it with an invitation code.
- Sign in from both the PC and the smartphone.

## 6. Free tier behavior and monitoring

- **App Service F1**: no Always On. After about 20 minutes without traffic the app is unloaded; the first request then waits for a cold start (tens of seconds). Limits: 60 CPU minutes/day, 1 GB RAM, 1 GB storage, no custom domain/TLS and no SLA. When the daily CPU quota ends, the app stops until the next day (no charge).
- **Azure SQL free tier**: auto-pause after 15 minutes without activity (non-configurable on the free tier); the first query wakes it, adding a few seconds (handled by the API retries). Monthly limits: 100,000 vCore-seconds and 32 GB; with Auto-pause the database stops until the next month when they are exhausted (no charge).
- **Monitoring**:
  - SQL database → **Overview** → **Free monthly vCore amount** → remaining seconds.
  - App Service → **Metrics** → **CPU Time**.
- **No custom domain** on F1: the app uses the Azure hostname `https://<webapp-name>.azurewebsites.net`.

## Troubleshooting

- **500.30 / startup error**: check the `ConnectionStrings__Default` application setting and the **Log stream**; verify the SQL firewall allows Azure services and that the login/password are correct.
- **First request slow or timing out**: cold start of the app plus SQL wake-up. Wait a few seconds and retry; the API already retries transient SQL errors.
- **Login does not stick**: make sure the app is opened via `https://` (HTTPS Only on). Without `WEBSITE_INSTANCE_ID` (for example when self-hosting outside Azure), set `DataProtection__KeysPath` to a persistent directory.
- **Migrations not applied**: confirm the environment is `Production` and `Database__ApplyMigrationsOnStartup` is not set to `false`.
