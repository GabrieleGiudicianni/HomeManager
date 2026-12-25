# Deploy di HomeManager su Azure (free tier)

> 🇬🇧 English version: [deploy-azure.md](deploy-azure.md)

Questa guida pubblica HomeManager su **Azure App Service F1** (Linux, .NET 10, tier sempre gratuito). L'API serve l'applicazione Vue compilata e mantiene un database **SQLite** nello storage persistente di App Service (`/home/data/homemanager.db`), quindi frontend, API e dati vivono su un'unica origine HTTPS e su un unico servizio sempre gratuito. Obiettivo di costo: **0 €/mese**, senza quota vCore e senza auto-pause del database.

## Account free: passaggio a Pay-As-You-Go

Un **account Azure free** include un credito che scade dopo 30 giorni. Alla scadenza del credito la sottoscrizione e le risorse vengono disabilitate se non si fa l'upgrade. **App Service F1** è sempre gratuito, quindi entro i 30 giorni passa la sottoscrizione a **Pay-As-You-Go** (scegliendo il piano di supporto **Basic – Included**) per mantenere l'app online dopo il periodo di prova. Restando sul piano **F1 Free** la bolletta resta a 0 €.

Prima di andare in produzione conviene anche creare un **avviso di budget** (Cost Management + Billing → Budgets, importo 1 €, avviso via email): è gratuito e serve solo a segnalarti se qualcosa inizia a costare.

## Configurazione di produzione

Il repository non contiene segreti: le impostazioni si forniscono come application settings di App Service (nell'interfaccia attuale del portale: **Settings → Environment variables**).

| Impostazione | Valore | Note |
|---|---|---|
| `ConnectionStrings__Default` | `Data Source=/home/data/homemanager.db` | obbligatoria: file SQLite nello storage persistente di App Service |
| `SCM_DO_BUILD_DURING_DEPLOYMENT` | `false` | necessaria per il deploy zip: il pacchetto è già pubblicato e non va compilato da Oryx |
| `Database__ApplyMigrationsOnStartup` | `true` | già impostata in `appsettings.Production.json`; le migrazioni EF Core partono all'avvio |
| `DataProtection__KeysPath` | `/home/DataProtection-Keys` | opzionale: su App Service l'app rileva `WEBSITE_INSTANCE_ID` e usa automaticamente `$HOME/DataProtection-Keys`, così i cookie di login sopravvivono a riavvii e deploy |

L'app crea automaticamente `/home/data` se non esiste. `/home` è lo storage persistente di App Service (1 GB incluso in F1): riavvii e deploy zip sostituiscono `/home/site/wwwroot` ma non toccano `/home/data`. Cancellare o ricreare la Web App elimina il file del database, quindi tieni un backup (vedi sotto). Non c'è nessun server, login o password per il database.

## 1. Resource group

Portale Azure → **Resource groups** → **Create**. Ad esempio `rg-homemanager`. La regione del resource group è solo un metadato.

## 2. App Service (F1)

1. Crea una **Web App** (Portale Azure → **Create a resource** → **Web App** → **Create**):
   - **Publish**: Code
   - **Runtime stack**: .NET 10 (Linux)
   - **Region**: scegli una regione con quota F1 disponibile. Se la creazione fallisce con *Current Limit (F1 App Service instances): 0*, seleziona un'altra regione (ad esempio **West Europe** o **Italy North**).
   - **App Service Plan**: crea un nuovo piano con tier **F1 Free** (ad esempio `ASP-rghomemanager-...`)
   - **Database**: lascia vuoto / **No**
   - **Application Insights**: **Not enabled**
2. Dopo la creazione, copia l'URL pubblico reale da **Overview → Default domain**. Se **Secure unique default hostname** è attivo, l'URL non è `https://<nome>.azurewebsites.net` ma contiene un suffisso univoco, ad esempio `https://homemanager-<hash>.<regione>-01.azurewebsites.net`. Condividi e salva nei segnalibri sempre quell'URL.
3. In **Settings → Configuration → General settings**:
   - **HTTPS Only**: **On**
   - **Startup Command**: facoltativo su App Service Linux .NET (l'entry point viene rilevato automaticamente). Se il campo non c'è o è vuoto, lascia stare; se serve, usa `dotnet HomeManager.Api.dll`.
   - **Save**
4. In **Settings → Environment variables** (il nome attuale di *Application settings*) aggiungi:
   - `ConnectionStrings__Default` = `Data Source=/home/data/homemanager.db`
   - `SCM_DO_BUILD_DURING_DEPLOYMENT` = `false`
   **Apply / Save** (l'app si riavvia).
5. Per confermare il piano gratuito, apri la risorsa **App Service plan** (`ASP-...`) dal resource group → **Overview** mostra **Pricing tier: Free** (oppure **Settings → Scale up** mostra Free F1).
6. Log: **Monitoring → Log stream** mostra l'avvio e l'esito delle migrazioni.

## 3. Publish e deploy

Dalla radice del repository:

```powershell
.\scripts\publish.ps1
```

Lo script compila il frontend Vue, pubblica l'API con il frontend copiato in `wwwroot` e crea `artifacts/homemanager.zip`.

**Opzione A — Kudu Quick Deploy (portale, funziona su App Service Linux)**:

1. Apri la Web App → **Development Tools → Advanced Tools** → **Go** (oppure apri `https://<webapp-name>-<hash>.scm.<regione>-01.azurewebsites.net`).
2. Apri **Deployments → Quick Deploy** (o **New Deployment**). La pagina classica `/ZipDeployUI` **non** esiste su App Service Linux: usa Quick Deploy nella nuova interfaccia Kudu.
3. Trascina `artifacts/homemanager.zip` nella pagina (o **Browse Files**) e attendi la fine del deploy; **History** mostra l'esito.
4. Poiché `SCM_DO_BUILD_DURING_DEPLOYMENT=false` è impostata, lo step **Building** viene saltato. Senza di essa Oryx prova a compilare lo zip già pubblicato e fallisce con *"Couldn't detect a version for the platform 'dotnet'"*.

**Opzione B — Azure CLI** (dalla radice del repository):

```powershell
az login
az webapp deploy --resource-group rg-homemanager --name <webapp-name> --src-path artifacts/homemanager.zip --type zip
```

Al primo avvio l'API crea il file SQLite se necessario, applica le migrazioni EF Core pendenti, poi serve l'app all'URL **Default domain** del punto 2.2.

## 4. Primi controlli

- Apri l'URL da **Overview → Default domain**: appare la pagina di login su HTTPS. La prima richiesta può richiedere 20–30 secondi (cold start F1).
- `GET /api/health` risponde `{"status":"ok", ...}`.
- Registra i due account reali, crea la casa o entra con il codice invito.
- Verifica il login da PC e smartphone. Su iPhone apri l'URL in **Safari** → Condividi → **Aggiungi alla schermata Home**: la PWA viene installata con la propria icona e si apre in modalità standalone. Dopo la prima visita il service worker mette in cache la shell dell'app, così i cold start successivi mostrano l'app e l'avviso di avvio invece di una pagina bianca mentre l'API si risveglia.

## 5. Comportamento del free tier, costi, monitoraggio e backup

- **App Service F1**: niente Always On. Dopo circa 20 minuti senza traffico l'app viene scaricata; la prima richiesta attende il cold start (decine di secondi). Limiti: 60 minuti CPU/giorno, 1 GB RAM, 1 GB storage, niente dominio personalizzato/TLS e nessuno SLA. Esaurita la quota CPU giornaliera, l'app si ferma fino al giorno dopo (nessun costo).
- **Database SQLite**: il file si trova in `/home/data/homemanager.db` e non ha quota vCore mensile, auto-pause né costo del database. App Service F1 gira su una singola istanza, quindi la concorrenza di SQLite non è un problema per un'app di famiglia. All'avvio l'app imposta esplicitamente `PRAGMA journal_mode=DELETE` (rollback journal): `/home` è storage di rete, dove la modalità WAL è sconsigliata, e il file del database resta unico e autonomo senza file `-wal`/`-shm` affiancati. Il file del database è piccolo (poche centinaia di KB).
- **Monitoraggio**:
  - App Service → **Metrics** → **CPU Time**.
  - **Cost Management + Billing → Cost analysis**: deve mostrare **0,00 €** su `rg-homemanager`.
  - **Cost Management + Billing → Budgets**: crea un budget mensile da 1 € con avviso email.
- **Backup**: il file del database non è in git e non è incluso nei pacchetti di deploy. Poiché SQLite gira in modalità rollback journal, il file principale contiene tutti i dati confermati e non c'è nessun file `-wal` affiancato da scaricare. Per salvarlo, ferma la Web App (così la copia è coerente), apri **Development Tools → Advanced Tools** → Kudu e scarica `/home/data/homemanager.db` (File Manager/Debug console oppure endpoint VFS di Kudu `/api/vfs/home/data/homemanager.db` con le credenziali di deploy), poi riavvia la Web App. Se esistono file `homemanager.db-wal` e `homemanager.db-shm` di una versione precedente, il primo avvio di questa versione li riversa nel file principale; altrimenti scaricali anche tu con l'app ferma. Per ripristinare, ferma l'app, ricarica il file in `/home/data/homemanager.db`, rimuovi eventuali file `-wal`/`-shm` vecchi e riavviala.
- **Niente dominio personalizzato** su F1: l'app usa l'URL Default domain di Azure.

## 6. Aggiornare l'app pubblicata

1. Implementa la modifica in locale, poi esegui test e build:
   ```powershell
   dotnet test HomeManager.slnx
   npm run build --prefix web
   ```
2. Se la modifica tocca lo schema del database, aggiungi una migrazione EF Core (viene inclusa nel pacchetto pubblicato e applicata automaticamente al successivo avvio in produzione):
   ```powershell
   dotnet tool run dotnet-ef migrations add <NomeMigrazione> --project src/HomeManager.Infrastructure --startup-project src/HomeManager.Api
   ```
3. Crea il nuovo pacchetto:
   ```powershell
   .\scripts\publish.ps1
   ```
4. Ricarica `artifacts/homemanager.zip` con **Quick Deploy** (o `az webapp deploy`). App Service riavvia l'app; c'è un breve downtime durante il riavvio, accettabile per un'app di famiglia. Il database SQLite in `/home/data` e le impostazioni dell'App Service restano invariati.
5. Verifica `/api/health`, fai login e prova la modifica. Se il browser mostra ancora il frontend precedente, forza il refresh (`Ctrl+F5`). La PWA installata mantiene la shell precedente in cache finché non vengono chiuse tutte le schede/istanze dell'app: chiudila dal selettore app e riaprila per caricare la nuova versione.
6. Per tornare indietro, pubblica dal commit precedente e ricarica quello zip. Scrivi le migrazioni in modo compatibile con la versione precedente nello stesso deploy (evita di cancellare colonne ancora usate dal vecchio codice).

I segreti restano nelle Environment variables di Azure e non vengono mai committati.

## 7. Passaggio una tantum da Azure SQL a SQLite

L'app è stata inizialmente pubblicata con Azure SQL free tier e poi spostata su SQLite perché la quota vCore gratuita era troppo stretta per un uso quotidiano normale (ogni risveglio costa circa 600 vCore-secondi per la coda di auto-pause di 15 minuti). I dati in Azure SQL erano di prova e non sono stati migrati:

1. In **Settings → Environment variables**, cambia `ConnectionStrings__Default` in `Data Source=/home/data/homemanager.db`.
2. Carica subito il nuovo `artifacts/homemanager.zip` compilato dalla versione SQLite (l'app si riavvia; prevedi un breve downtime finché la vecchia versione viene sostituita).
3. Verifica `/api/health`, registra di nuovo gli account e ricrea la casa.
4. Elimina il database SQL e il server SQL da `rg-homemanager` (ad esempio `HomeManager` e `homemanager-sql-gabry`) così non restano risorse inutilizzate. Controlla che **Cost analysis** mostri ancora 0,00 €.

## Risoluzione problemi

- **500.30 / errore di avvio**: controlla che `ConnectionStrings__Default` sia esattamente `Data Source=/home/data/homemanager.db` e guarda il **Log stream**.
- **Prima richiesta lenta o in timeout**: cold start dell'app F1. Attendi qualche secondo e riprova.
- **Il login non resta salvato**: assicurati di aprire l'app via `https://` (HTTPS Only attivo) e con l'URL esatto del Default domain. Senza `WEBSITE_INSTANCE_ID` (ad esempio con hosting diverso da Azure), imposta `DataProtection__KeysPath` su una cartella persistente.
- **Migrazioni non applicate**: verifica che l'ambiente sia `Production` e che `Database__ApplyMigrationsOnStartup` non sia `false`.
- **Dati persi dopo un deploy**: controlla che la connection string punti a `/home/data/...` (persistente) e non a un percorso dentro `/home/site/wwwroot` o al filesystem temporaneo; `/home/data` sopravvive a deploy e riavvii.
- **La creazione fallisce con `Current Limit (F1 App Service instances): 0`**: la sottoscrizione non ha quota F1 in quella regione; crea la Web App in un'altra regione.
- **Il deploy fallisce con "Couldn't detect a version for the platform 'dotnet'"**: Oryx ha provato a compilare lo zip già pubblicato; imposta `SCM_DO_BUILD_DURING_DEPLOYMENT=false` nelle Environment variables e rifai il deploy.
- **`/ZipDeployUI` restituisce 404**: su App Service Linux usa **Deployments → Quick Deploy** in Kudu oppure `az webapp deploy`.
- **Sito non trovato / errore DNS**: copia l'URL da **Overview → Default domain** invece di digitarlo; l'hostname univoco contiene un hash.
- **Sottoscrizione disabilitata dopo 30 giorni**: il credito dell'account Azure free è scaduto; passa a Pay-As-You-Go (piano di supporto Basic) per riattivare le risorse e mantenere il tier sempre gratuito.
- **La prima visita dopo l'installazione della PWA è ancora lenta**: il service worker prende il controllo solo dopo la prima visita riuscita; dalla seconda visita la shell in cache copre il cold start.
- **La PWA mostra ancora la versione precedente dopo un deploy**: il service worker mantiene la shell vecchia finché non vengono chiuse tutte le schede/istanze dell'app. Chiudi e riapri l'app (oppure forza il refresh su PC); al successivo avvio il nuovo worker si attiva e carica la nuova versione.
