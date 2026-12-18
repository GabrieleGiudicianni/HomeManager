# Deploy di HomeManager su Azure (free tier)

> 🇬🇧 English version: [deploy-azure.md](deploy-azure.md)

Questa guida pubblica HomeManager su **Azure App Service F1** (Linux, .NET 10, tier sempre gratuito) con **Azure SQL Database free tier** (Auto-pause). L'API serve anche l'applicazione Vue compilata, quindi tutta l'app vive su un'unica origine HTTPS. Obiettivo di costo: **0 €/mese** entro i limiti gratuiti.

## Configurazione di produzione

Il repository non contiene segreti: connection string e chiavi si forniscono come application settings di App Service (variabili d'ambiente).

| Impostazione | Valore | Note |
|---|---|---|
| `ConnectionStrings__Default` | connection string qui sotto | obbligatoria |
| `Database__ApplyMigrationsOnStartup` | `true` | già impostata in `appsettings.Production.json`; le migrazioni EF Core partono all'avvio |
| `DataProtection__KeysPath` | `/home/DataProtection-Keys` | opzionale: su App Service l'app rileva `WEBSITE_INSTANCE_ID` e usa automaticamente `$HOME/DataProtection-Keys`, così i cookie di login sopravvivono a riavvii e deploy |

Template della connection string (compila server, login e password):

```
Server=tcp:<server-name>.database.windows.net,1433;Initial Catalog=HomeManager;Persist Security Info=False;User ID=<login>;Password=<password>;MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;
```

L'API riprova gli errori SQL transitori (fino a 5 tentativi con backoff esponenziale) e usa un command timeout di 60 secondi, così la prima richiesta dopo l'auto-pause di Azure SQL ha il tempo di risvegliare il database.

## 1. Resource group

Portale Azure → **Resource groups** → **Crea**. Ad esempio `rg-homemanager` in *West Europe* (o la regione più vicina).

## 2. Azure SQL Database (free tier)

1. Crea un **database SQL** nello stesso resource group.
2. **Server**: crea un nuovo server (ad esempio `homemanager-sql`), stessa regione, **autenticazione SQL** con login amministratore e password robusta. Conservali al sicuro.
3. **Database**: nome `HomeManager`.
4. **Compute + storage**: scegli l'offerta **Free** (serverless, 100.000 vCore-secondi/mese, 32 GB, fino a 10 database). Mantieni il comportamento **Auto-pause** quando la quota mensile gratuita è esaurita — è ciò che garantisce **zero addebiti**; se scegli di continuare, paghi l'eccedenza.
5. Dopo la creazione, apri il **server** SQL → **Networking** → **Firewall**:
   - imposta **Allow Azure services and resources to access this server** su **Sì** (permette la connessione da App Service);
   - facoltativamente aggiungi l'IP del tuo PC se vuoi ispezionare il database con SSMS / Rider.
6. Nella **Overview** del database dovresti vedere **Free monthly vCore amount**: da lì puoi controllare i vCore-secondi rimanenti (metriche `Free amount consumed` / `Free amount remaining`).

## 3. App Service (F1)

1. Crea una **Web App**:
   - **Publish**: Code
   - **Runtime stack**: .NET 10 (Linux)
   - **Region**: uguale al server SQL
   - **App Service Plan**: crea un nuovo piano con tier **F1 Free**
2. In **Configuration → General settings**:
   - **HTTPS Only**: On
   - **Startup Command**: `dotnet HomeManager.Api.dll` (usalo se App Service non rileva da solo l'entry point)
3. In **Configuration → Application settings** aggiungi `ConnectionStrings__Default` con la connection string qui sopra. Salva (l'app si riavvia).
4. Log: **Monitoring → Log stream** mostra l'avvio, l'esito delle migrazioni e i tentativi di risveglio SQL.

## 4. Publish e deploy

Dalla radice del repository:

```powershell
.\scripts\publish.ps1
```

Lo script compila il frontend Vue, pubblica l'API con il frontend copiato in `wwwroot` e crea `artifacts/homemanager.zip`.

**Opzione A — Azure CLI** (dalla radice del repository):

```powershell
az webapp deploy --resource-group rg-homemanager --name <webapp-name> --src-path artifacts/homemanager.zip --type zip
```

**Opzione B — portale Azure**:

1. Apri la Web App → **Advanced Tools** → **Go** (Kudu).
2. Apri **Zip Push Deploy** (`https://<webapp-name>.scm.azurewebsites.net/ZipDeployUI`).
3. Trascina `artifacts/homemanager.zip` nella pagina e attendi la fine del deploy.

Al primo avvio l'API applica le migrazioni EF Core pendenti (riprovando mentre SQL si risveglia), poi serve l'app su `https://<webapp-name>.azurewebsites.net`.

## 5. Primi controlli

- Apri `https://<webapp-name>.azurewebsites.net`: appare la pagina di login su HTTPS.
- `GET /api/health` risponde `{"status":"ok", ...}`.
- Registra i due account reali, crea la casa o entra con il codice invito.
- Verifica il login da PC e smartphone.

## 6. Comportamento del free tier e monitoraggio

- **App Service F1**: niente Always On. Dopo circa 20 minuti senza traffico l'app viene scaricata; la prima richiesta attende il cold start (decine di secondi). Limiti: 60 minuti CPU/giorno, 1 GB RAM, 1 GB storage, niente dominio personalizzato/TLS e nessuno SLA. Esaurita la quota CPU giornaliera, l'app si ferma fino al giorno dopo (nessun costo).
- **Azure SQL free tier**: auto-pause dopo 15 minuti senza attività (non disattivabile sul free tier); la prima query lo risveglia, aggiungendo qualche secondo (gestito dai retry dell'API). Limiti mensili: 100.000 vCore-secondi e 32 GB; con Auto-pause il database si ferma fino al mese successivo quando si esauriscono (nessun costo).
- **Monitoraggio**:
  - Database SQL → **Overview** → **Free monthly vCore amount** → secondi rimanenti.
  - App Service → **Metrics** → **CPU Time**.
- **Niente dominio personalizzato** su F1: l'app usa l'hostname Azure `https://<webapp-name>.azurewebsites.net`.

## Risoluzione problemi

- **500.30 / errore di avvio**: controlla l'application setting `ConnectionStrings__Default` e il **Log stream**; verifica che il firewall SQL permetta i servizi Azure e che login/password siano corretti.
- **Prima richiesta lenta o in timeout**: cold start dell'app più risveglio di SQL. Attendi qualche secondo e riprova; l'API riprova già gli errori SQL transitori.
- **Il login non resta salvato**: assicurati di aprire l'app via `https://` (HTTPS Only attivo). Senza `WEBSITE_INSTANCE_ID` (ad esempio con hosting diverso da Azure), imposta `DataProtection__KeysPath` su una cartella persistente.
- **Migrazioni non applicate**: verifica che l'ambiente sia `Production` e che `Database__ApplyMigrationsOnStartup` non sia `false`.
