# Deploy di HomeManager su Azure (free tier)

> 🇬🇧 English version: [deploy-azure.md](deploy-azure.md)

Questa guida pubblica HomeManager su **Azure App Service F1** (Linux, .NET 10, tier sempre gratuito) con **Azure SQL Database free tier** (Auto-pause). L'API serve anche l'applicazione Vue compilata, quindi tutta l'app vive su un'unica origine HTTPS. Obiettivo di costo: **0 €/mese** entro i limiti gratuiti.

## Account free: passaggio a Pay-As-You-Go

Un **account Azure free** include un credito che scade dopo 30 giorni (più 12 mesi di alcuni servizi gratuiti). Alla scadenza del credito la sottoscrizione e le risorse vengono disabilitate se non si fa l'upgrade. I due servizi usati qui — **Azure SQL free tier** e **App Service F1** — sono sempre gratuiti, quindi entro i 30 giorni passa la sottoscrizione a **Pay-As-You-Go** (scegliendo il piano di supporto **Basic – Included**) per mantenere l'app online dopo il periodo di prova. Con i limiti gratuiti e le impostazioni di sicurezza qui sotto la bolletta resta a 0 €.

Prima di andare in produzione conviene anche creare un **avviso di budget** (Cost Management + Billing → Budgets, importo 1 €, avviso via email): è gratuito e serve solo a segnalarti se qualcosa inizia a costare.

## Configurazione di produzione

Il repository non contiene segreti: connection string e chiavi si forniscono come application settings di App Service (nell'interfaccia attuale del portale: **Settings → Environment variables**).

| Impostazione | Valore | Note |
|---|---|---|
| `ConnectionStrings__Default` | connection string qui sotto | obbligatoria |
| `SCM_DO_BUILD_DURING_DEPLOYMENT` | `false` | necessaria per il deploy zip: il pacchetto è già pubblicato e non va compilato da Oryx |
| `Database__ApplyMigrationsOnStartup` | `true` | già impostata in `appsettings.Production.json`; le migrazioni EF Core partono all'avvio |
| `DataProtection__KeysPath` | `/home/DataProtection-Keys` | opzionale: su App Service l'app rileva `WEBSITE_INSTANCE_ID` e usa automaticamente `$HOME/DataProtection-Keys`, così i cookie di login sopravvivono a riavvii e deploy |

Template della connection string (compila server, login e password):

```
Server=tcp:<server-name>.database.windows.net,1433;Initial Catalog=HomeManager;Persist Security Info=False;User ID=<login>;Password=<password>;MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;
```

L'API riprova gli errori SQL transitori (fino a 5 tentativi con backoff esponenziale) e usa un command timeout di 60 secondi, così la prima richiesta dopo l'auto-pause di Azure SQL ha il tempo di risvegliare il database.

## 1. Resource group

Portale Azure → **Resource groups** → **Create**. Ad esempio `rg-homemanager`. La regione del resource group è solo un metadato; le risorse possono stare in regioni diverse.

## 2. Azure SQL Database (free tier)

1. Crea un **database SQL** nello stesso resource group: cerca **SQL Database** → **Create**.
2. **Server**: clicca **Create new** (ad esempio `homemanager-sql`), scegli una regione disponibile (ad esempio **France Central**; se la sottoscrizione segnala che non può creare un server in quella regione, provane un'altra), **autenticazione SQL** con login amministratore e password robusta. Conservali al sicuro.
3. **Database**: nome `HomeManager`.
4. **Offerta gratuita**: nella tab **Basics** clicca **Apply offer** nel riquadro viola dell'offerta free. Verifica che **Compute + storage** mostri l'offerta **Free** (serverless, 2 vCore, 100.000 vCore-secondi/mese, 32 GB, fino a 10 database) e non un tier a consumo (il wizard di default può proporre Hyperscale/General Purpose con un costo mensile). Se viene chiesto il comportamento a esaurimento della quota gratuita mensile, scegli **Auto-pause** (nel portale: **Overage billing: Disabled**): è ciò che garantisce **zero addebiti**; se scegli di continuare, paghi l'eccedenza.
5. **Networking**: **Public endpoint**, **Allow Azure services and resources to access this server** = **Yes**, facoltativo **Add current client IP address** se vuoi ispezionare il database dal PC.
6. Dopo la creazione, apri il **server** SQL → **Networking** → **Firewall** e verifica:
   - **Public network access** = **Selected networks** (non *Disabled*);
   - **Allow Azure services and resources to access this server** spuntato;
   - **Save** (il pulsante è disabilitato quando non ci sono modifiche da salvare).
7. Nella pagina **Compute + storage** del database il riepilogo costi deve mostrare **Estimated storage cost / month: 0.00 USD**, **Overage billing: Disabled** e **Compute cost / vCore second: 0.000000 USD**. Nella **Overview** del database dovresti vedere **Free monthly vCore amount**: da lì controlli i vCore-secondi rimanenti (metriche `Free amount consumed` / `Free amount remaining`).

## 3. App Service (F1)

1. Crea una **Web App** (Portale Azure → **Create a resource** → **Web App** → **Create**):
   - **Publish**: Code
   - **Runtime stack**: .NET 10 (Linux)
   - **Region**: scegli una regione con quota F1 disponibile. Se la creazione fallisce con *Current Limit (F1 App Service instances): 0*, seleziona un'altra regione (ad esempio **West Europe** o **Italy North**). La regione dell'App Service non deve essere uguale a quella del server SQL.
   - **App Service Plan**: crea un nuovo piano con tier **F1 Free** (ad esempio `ASP-rghomemanager-...`)
   - **Database**: lascia vuoto / **No** (il database SQL esiste già)
   - **Application Insights**: **Not enabled**
2. Dopo la creazione, copia l'URL pubblico reale da **Overview → Default domain**. Se **Secure unique default hostname** è attivo, l'URL non è `https://<nome>.azurewebsites.net` ma contiene un suffisso univoco, ad esempio `https://homemanager-<hash>.<regione>-01.azurewebsites.net`. Condividi e salva nei segnalibri sempre quell'URL.
3. In **Settings → Configuration → General settings**:
   - **HTTPS Only**: **On**
   - **Startup Command**: facoltativo su App Service Linux .NET (l'entry point viene rilevato automaticamente). Se il campo non c'è o è vuoto, lascia stare; se serve, usa `dotnet HomeManager.Api.dll`.
   - **Save**
4. In **Settings → Environment variables** (il nome attuale di *Application settings*) aggiungi:
   - `ConnectionStrings__Default` con la connection string qui sopra;
   - `SCM_DO_BUILD_DURING_DEPLOYMENT` = `false`.
   **Apply / Save** (l'app si riavvia).
5. Per confermare il piano gratuito, apri la risorsa **App Service plan** (`ASP-...`) dal resource group → **Overview** mostra **Pricing tier: Free** (oppure **Settings → Scale up** mostra Free F1).
6. Log: **Monitoring → Log stream** mostra l'avvio, l'esito delle migrazioni e i tentativi di risveglio SQL.

## 4. Publish e deploy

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

Al primo avvio l'API applica le migrazioni EF Core pendenti (riprovando mentre SQL si risveglia), poi serve l'app all'URL **Default domain** del punto 3.2.

## 5. Primi controlli

- Apri l'URL da **Overview → Default domain**: appare la pagina di login su HTTPS. La prima richiesta può richiedere 20–30 secondi (cold start F1, risveglio SQL e migrazioni).
- `GET /api/health` risponde `{"status":"ok", ...}`.
- Registra i due account reali, crea la casa o entra con il codice invito.
- Verifica il login da PC e smartphone (su iPhone apri l'URL in **Safari** → Condividi → **Aggiungi alla schermata Home**).

## 6. Comportamento del free tier, conteggio costi e monitoraggio

- **App Service F1**: niente Always On. Dopo circa 20 minuti senza traffico l'app viene scaricata; la prima richiesta attende il cold start (decine di secondi). Limiti: 60 minuti CPU/giorno, 1 GB RAM, 1 GB storage, niente dominio personalizzato/TLS e nessuno SLA. Esaurita la quota CPU giornaliera, l'app si ferma fino al giorno dopo (nessun costo).
- **Azure SQL free tier**: auto-pause dopo **15 minuti** senza attività (fisso sul free tier); la prima query lo risveglia, aggiungendo qualche secondo (gestito dai retry dell'API).
  - Finché il database è online consuma almeno il minimo effettivo, circa **0,68 vCore** al secondo (memoria minima 2,02 GB / 3 GB), fino a 2 vCore sotto carico. Ogni risveglio costa quindi almeno 15 minuti × 0,68 ≈ **600 vCore-secondi** prima di tornare in pausa.
  - Limiti mensili: **100.000 vCore-secondi** (circa **3.300 vCore-secondi/giorno** su 30 giorni) e 32 GB. In pratica resti tranquillamente sotto il 70–80% con **2–3 sessioni separate al giorno**; 5 sessioni ben distanziate al giorno ti portano vicino al limite. Raggruppare l'uso in un'unica sessione breve evita di pagare più code di auto-pause.
  - **Le connessioni aperte impediscono l'auto-pause** (ad esempio SSMS o un query editor lasciato collegato): a 0,68 vCore continui il credito si esaurisce in circa 1,7 giorni. Chiudile quando hai finito.
  - Con **Auto-pause**, esaurita la quota gratuita mensile il database resta in pausa fino al 1° del mese successivo (l'app dà errori di connessione fino al reset, nessun addebito). Controlla ogni tanto il valore rimanente.
- **Monitoraggio**:
  - Database SQL → **Overview** → **Free monthly vCore amount** → secondi rimanenti.
  - App Service → **Metrics** → **CPU Time**.
  - **Cost Management + Billing → Cost analysis**: deve mostrare **0,00 €** su `rg-homemanager`.
  - **Cost Management + Billing → Budgets**: crea un budget mensile da 1 € con avviso email.
- **Niente dominio personalizzato** su F1: l'app usa l'URL Default domain di Azure.

## 7. Aggiornare l'app pubblicata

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
4. Ricarica `artifacts/homemanager.zip` con **Quick Deploy** (o `az webapp deploy`). App Service riavvia l'app; c'è un breve downtime durante il riavvio, accettabile per un'app di famiglia. Database e impostazioni dell'App Service restano invariati.
5. Verifica `/api/health`, fai login e prova la modifica. Se il browser mostra ancora il frontend precedente, forza il refresh (`Ctrl+F5`).
6. Per tornare indietro, pubblica dal commit precedente e ricarica quello zip. Scrivi le migrazioni in modo compatibile con la versione precedente nello stesso deploy (evita di cancellare colonne ancora usate dal vecchio codice).

I segreti restano nelle Environment variables di Azure e non vengono mai committati.

## Risoluzione problemi

- **500.30 / errore di avvio**: controlla la variabile d'ambiente `ConnectionStrings__Default` e il **Log stream**; verifica che il firewall SQL permetta i servizi Azure e che login/password siano corretti.
- **Prima richiesta lenta o in timeout**: cold start dell'app più risveglio di SQL. Attendi qualche secondo e riprova; l'API riprova già gli errori SQL transitori.
- **Il login non resta salvato**: assicurati di aprire l'app via `https://` (HTTPS Only attivo) e con l'URL esatto del Default domain. Senza `WEBSITE_INSTANCE_ID` (ad esempio con hosting diverso da Azure), imposta `DataProtection__KeysPath` su una cartella persistente.
- **Migrazioni non applicate**: verifica che l'ambiente sia `Production` e che `Database__ApplyMigrationsOnStartup` non sia `false`.
- **La creazione fallisce con `Current Limit (F1 App Service instances): 0`**: la sottoscrizione non ha quota F1 in quella regione; crea la Web App in un'altra regione. Il database SQL può restare dov'è.
- **Il wizard SQL mostra un costo mensile**: torna su **Basics**, clicca **Apply offer** e verifica che **Compute + storage** mostri **Free** e **Overage billing: Disabled**.
- **Il deploy fallisce con "Couldn't detect a version for the platform 'dotnet'"**: Oryx ha provato a compilare lo zip già pubblicato; imposta `SCM_DO_BUILD_DURING_DEPLOYMENT=false` nelle Environment variables e rifai il deploy.
- **`/ZipDeployUI` restituisce 404**: su App Service Linux usa **Deployments → Quick Deploy** in Kudu oppure `az webapp deploy`.
- **Sito non trovato / errore DNS**: copia l'URL da **Overview → Default domain** invece di digitarlo; l'hostname univoco contiene un hash.
- **Sottoscrizione disabilitata dopo 30 giorni**: il credito dell'account Azure free è scaduto; passa a Pay-As-You-Go (piano di supporto Basic) per riattivare le risorse e mantenere i tier sempre gratuiti.
