# Deploying HomeManager on Azure (free tier)

> 🇮🇹 Italian version: [deploy-azure.it.md](deploy-azure.it.md)

This guide deploys HomeManager to **Azure App Service F1** (Linux, .NET 10, always-free tier) with an **Azure SQL Database free tier** (Auto-pause). The API also serves the compiled Vue app, so the whole app lives on one HTTPS origin. Target cost: **0 €/month** within the free limits.

## Free account: upgrade to Pay-As-You-Go

An **Azure free account** gives a credit that expires after 30 days (and 12 months of some free services). When the credit expires the subscription and its resources are disabled unless you upgrade. The two services used here — **Azure SQL free tier** and **App Service F1** — are always-free, so upgrade the subscription to **Pay-As-You-Go** within the 30 days (choose the **Basic – Included** support plan) to keep the app online after the trial period. Keep the free limits and the safety settings below and the bill stays at 0 €.

Before going live, also create a **budget alert** (Cost Management + Billing → Budgets, amount 1 €, email alert): it is free and only notifies you if something starts costing money.

## Production configuration

The repository contains no secrets: connection strings and keys are supplied as App Service application settings (in the current portal UI: **Settings → Environment variables**).

| Setting | Value | Notes |
|---|---|---|
| `ConnectionStrings__Default` | connection string below | required |
| `SCM_DO_BUILD_DURING_DEPLOYMENT` | `false` | required for zip deploy: the package is already published and must not be built by Oryx |
| `Database__ApplyMigrationsOnStartup` | `true` | already set in `appsettings.Production.json`; EF Core migrations run at startup |
| `DataProtection__KeysPath` | `/home/DataProtection-Keys` | optional: on App Service the app detects `WEBSITE_INSTANCE_ID` and uses `$HOME/DataProtection-Keys` automatically, so sign-in cookies survive restarts and deployments |

Connection string template (fill in server, login and password):

```
Server=tcp:<server-name>.database.windows.net,1433;Initial Catalog=HomeManager;Persist Security Info=False;User ID=<login>;Password=<password>;MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;
```

The API retries transient SQL errors (up to 5 attempts with exponential backoff) and uses a 60-second command timeout, so the first request after Azure SQL auto-pause has time to wake the database.

## 1. Resource group

Azure portal → **Resource groups** → **Create**. For example `rg-homemanager`. The resource group location is only metadata; the resources can live in different regions.

## 2. Azure SQL Database (free tier)

1. Create a **SQL database** in the same resource group: search **SQL Database** → **Create**.
2. **Server**: click **Create new** (for example `homemanager-sql`), choose an available region (for example **France Central**; if the subscription reports that it cannot create a server in a region, try another one), **SQL authentication** with an admin login and a strong password. Store them safely.
3. **Database**: name `HomeManager`.
4. **Free offer**: click **Apply offer** in the purple free-tier banner of the **Basics** tab. Check that **Compute + storage** shows the **Free** offer (serverless, 2 vCores, 100,000 vCore-seconds/month, 32 GB, up to 10 databases) and not a paid tier (the default wizard may propose Hyperscale/General Purpose with a monthly cost). If prompted for the behavior when the monthly free amount is exhausted, choose **Auto-pause** (in the portal: **Overage billing: Disabled**) — this is what guarantees **no charges**. If you choose to continue instead, you pay for the overage.
5. **Networking**: **Public endpoint**, **Allow Azure services and resources to access this server** = **Yes**, optionally **Add current client IP address** if you want to inspect the database from your PC.
6. After creation, open the SQL **server** → **Networking** → **Firewall** and verify:
   - **Public network access** = **Selected networks** (not *Disabled*);
   - **Allow Azure services and resources to access this server** checked;
   - **Save** (the button is disabled when there is nothing to save).
7. In the database **Compute + storage** page the cost summary must show **Estimated storage cost / month: 0.00 USD**, **Overage billing: Disabled** and **Compute cost / vCore second: 0.000000 USD**. In the database **Overview** you should see **Free monthly vCore amount**: from there you can monitor the remaining vCore-seconds (metrics `Free amount consumed` / `Free amount remaining`).

## 3. App Service (F1)

1. Create a **Web App** (Azure portal → **Create a resource** → **Web App** → **Create**):
   - **Publish**: Code
   - **Runtime stack**: .NET 10 (Linux)
   - **Region**: choose a region with available F1 quota. If creation fails with *Current Limit (F1 App Service instances): 0*, select another region (for example **West Europe** or **Italy North**). The App Service region does not need to be the same as the SQL server region.
   - **App Service Plan**: create a new plan with the **F1 Free** tier (for example `ASP-rghomemanager-...`)
   - **Database**: leave empty / **No** (the SQL database already exists)
   - **Application Insights**: **Not enabled**
2. After creation, copy the real public URL from **Overview → Default domain**. If **Secure unique default hostname** is enabled, the URL is not `https://<name>.azurewebsites.net` but contains a unique suffix, for example `https://homemanager-<hash>.<region>-01.azurewebsites.net`. Always share and bookmark that URL.
3. In **Settings → Configuration → General settings**:
   - **HTTPS Only**: **On**
   - **Startup Command**: optional on Linux .NET App Service (the entry point is detected automatically). If the field is missing or empty, leave it as is; if needed, use `dotnet HomeManager.Api.dll`.
   - **Save**
4. In **Settings → Environment variables** (the current name of *Application settings*) add:
   - `ConnectionStrings__Default` with the connection string above;
   - `SCM_DO_BUILD_DURING_DEPLOYMENT` = `false`.
   **Apply / Save** (the app restarts).
5. To confirm the free plan, open the **App Service plan** resource (`ASP-...`) from the resource group → **Overview** shows **Pricing tier: Free** (or **Settings → Scale up** shows Free F1).
6. Logs: **Monitoring → Log stream** shows startup output, including migration results and SQL wake-up retries.

## 4. Publish and deploy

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

On the first start the API applies pending EF Core migrations (with retries while SQL wakes up), then serves the app at the **Default domain** URL from step 3.2.

## 5. First checks

- Open the URL from **Overview → Default domain**: the login page appears over HTTPS. The first request can take 20–30 seconds (F1 cold start, SQL wake-up and migrations).
- `GET /api/health` returns `{"status":"ok", ...}`.
- Register the two real accounts, create the house or join it with the invitation code.
- Sign in from both the PC and the smartphone (on iPhone, open the URL in **Safari** → Share → **Add to Home Screen**).

## 6. Free tier behavior, cost accounting and monitoring

- **App Service F1**: no Always On. After about 20 minutes without traffic the app is unloaded; the first request then waits for a cold start (tens of seconds). Limits: 60 CPU minutes/day, 1 GB RAM, 1 GB storage, no custom domain/TLS and no SLA. When the daily CPU quota ends, the app stops until the next day (no charge).
- **Azure SQL free tier**: auto-pause after **15 minutes** without activity (fixed on the free tier); the first query wakes it, adding a few seconds (handled by the API retries).
  - While the database is online it consumes at least its effective minimum, about **0.68 vCore** per second (minimum memory 2.02 GB / 3 GB), up to 2 vCores under load. Every wake-up therefore costs at least about 15 minutes × 0.68 ≈ **600 vCore-seconds** before it auto-pauses again.
  - Monthly limits: **100,000 vCore-seconds** (about **3,300 vCore-seconds/day** over 30 days) and 32 GB. That is roughly **2–3 separate sessions per day** to stay comfortably under 70–80%; 5 well-spaced sessions per day bring you close to the limit. Grouping usage in a single short session saves the auto-pause tail.
  - **Open connections prevent auto-pause** (for example SSMS or a query editor left connected): at 0.68 vCore continuously the allowance is exhausted in about 1.7 days. Close them when done.
  - With **Auto-pause**, once the monthly free amount is exhausted the database stays paused until the 1st of the next month (the app reports connection errors until reset, no charge). Check the remaining amount from time to time.
- **Monitoring**:
  - SQL database → **Overview** → **Free monthly vCore amount** → remaining seconds.
  - App Service → **Metrics** → **CPU Time**.
  - **Cost Management + Billing → Cost analysis**: must show **0.00 €** on `rg-homemanager`.
  - **Cost Management + Billing → Budgets**: create a 1 € monthly budget with an email alert.
- **No custom domain** on F1: the app uses the Azure Default domain URL.

## 7. Updating the deployed app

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
4. Deploy `artifacts/homemanager.zip` again with **Quick Deploy** (or `az webapp deploy`). App Service restarts the app; there is a short downtime while it restarts, acceptable for a household app. The database and the App Service settings stay untouched.
5. Verify `/api/health`, sign in and test the change. If the browser still shows the previous frontend, force a refresh (`Ctrl+F5`).
6. To roll back, publish from the previous commit and deploy that zip. Write migrations so they stay compatible with the previous version during the same deploy (avoid dropping columns still used by the old code).

Secrets stay in Azure Environment variables and are never committed.

## Troubleshooting

- **500.30 / startup error**: check the `ConnectionStrings__Default` environment variable and the **Log stream**; verify the SQL firewall allows Azure services and that login/password are correct.
- **First request slow or timing out**: cold start of the app plus SQL wake-up. Wait a few seconds and retry; the API already retries transient SQL errors.
- **Login does not stick**: make sure the app is opened via `https://` (HTTPS Only on) and with the exact Default domain URL. Without `WEBSITE_INSTANCE_ID` (for example when self-hosting outside Azure), set `DataProtection__KeysPath` to a persistent directory.
- **Migrations not applied**: confirm the environment is `Production` and `Database__ApplyMigrationsOnStartup` is not set to `false`.
- **Creation fails with `Current Limit (F1 App Service instances): 0`**: the subscription has no F1 quota in that region; create the Web App in another region. The SQL database can stay where it is.
- **SQL wizard shows a paid monthly cost**: go back to **Basics**, click **Apply offer** and verify **Compute + storage** shows **Free** and **Overage billing: Disabled**.
- **Deploy fails with "Couldn't detect a version for the platform 'dotnet'"**: Oryx tried to build the prebuilt zip; set `SCM_DO_BUILD_DURING_DEPLOYMENT=false` in Environment variables and deploy again.
- **`/ZipDeployUI` returns 404**: on Linux App Service use **Deployments → Quick Deploy** in Kudu or `az webapp deploy`.
- **Site not found / DNS error**: copy the URL from **Overview → Default domain** instead of typing it; the unique hostname contains a hash.
- **Subscription disabled after 30 days**: the Azure free account credit expired; upgrade to Pay-As-You-Go (Basic support plan) to re-enable the resources and keep the always-free tiers.
