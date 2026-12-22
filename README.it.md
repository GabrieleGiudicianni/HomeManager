# HomeManager

Web app personale per organizzare la vita domestica in coppia: faccende, impegni, scadenze e promemoria in un unico posto, accessibile da PC e smartphone (PWA).

> 🇬🇧 English version: [README.md](README.md)

## Stack

- **Frontend:** Vue 3 + TypeScript + Vite + Pinia + Vue Router + Axios + vue-i18n
- **Backend:** ASP.NET Core Web API (.NET 10) + Entity Framework Core
- **Database:** SQLite (file nello storage persistente di App Service in produzione)

## Struttura

```
HomeManager.slnx
├─ src/
│  ├─ HomeManager.Api/            → endpoint HTTP, auth, configurazione
│  ├─ HomeManager.Domain/         → entità e regole di dominio
│  └─ HomeManager.Infrastructure/ → EF Core, DbContext, migrazioni
├─ tests/
│  └─ HomeManager.Api.Tests/      → xUnit
└─ web/                           → applicazione Vue 3
```

## Prerequisiti

- .NET SDK 10
- Node.js 22.18+ oppure 24.12+

## Avvio in sviluppo

**API**

```powershell
dotnet run --project src/HomeManager.Api --launch-profile https
```

- API: `https://localhost:7261`
- OpenAPI (solo in Development): `/openapi/v1.json`
- Health check: `GET /api/health`

**Frontend**

```powershell
npm install --prefix web
npm run dev --prefix web
```

- Web: `https://localhost:5173`
- Il dev server usa un certificato self-signed: al primo accesso il browser mostra un avviso, accettalo per continuare. Anche le credenziali di login e registrazione viaggiano quindi solo su HTTPS.
- Le chiamate a `/api` sono inoltrate all'API tramite il proxy di Vite configurato in `web/vite.config.ts`.

**Sicurezza in produzione:** l'API applica HSTS e cookie `Secure` + `HttpOnly` + `SameSite=Lax`; l'app va pubblicata solo dietro HTTPS (ad esempio Azure App Service o un reverse proxy con TLS) e senza esporre la porta HTTP. Fuori dallo sviluppo l'API si fida degli header inoltrati dal proxy che termina TLS.

**Database**

L'app usa SQLite, quindi non serve alcun server di database. La connection string di sviluppo si trova in `src/HomeManager.Api/appsettings.Development.json`:

```
Data Source=App_Data/homemanager.dev.db
```

Il file del database viene creato automaticamente in `src/HomeManager.Api/App_Data/` (ignorato da git) e le migrazioni EF Core vengono applicate all'avvio. `appsettings.json` non contiene connection string: in produzione va fornita tramite la variabile d'ambiente `ConnectionStrings__Default` (su Azure: `Data Source=/home/data/homemanager.db`).

## Pubblicazione e produzione

In produzione l'API serve l'applicazione Vue compilata da `wwwroot` sulla stessa origine, con fallback SPA per le rotte del client (`/login`, `/houses/...`) mentre le rotte `/api` sconosciute restano `404`.

**Build e pacchetto**

```powershell
.\scripts\publish.ps1
```

Durante la publish il progetto API esegue `npm ci` (se `web/node_modules` manca) e `npm run build`, poi copia `web/dist` nell'output. Risultato: `artifacts/publish/` e `artifacts/homemanager.zip`.

**Prova locale in modalità Production**

```powershell
.\scripts\run-production.ps1
```

Avvia l'app pubblicata su `https://localhost:7261` con un database SQLite locale in `artifacts/data/homemanager.production.db` (personalizzabile con `-ConnectionString`). Le migrazioni EF Core pendenti vengono applicate automaticamente all'avvio quando `Database:ApplyMigrationsOnStartup` è `true` (predefinito in Production). I cookie di produzione richiedono HTTPS.

**Deploy su Azure:** l'app è online su Azure (App Service F1 con database SQLite su storage persistente, 0 €/mese, nessuna quota vCore né auto-pause). La guida passo passo — con upgrade dell'account free, note dal deploy reale, backup e procedura di aggiornamento — è in [docs/deploy-azure.it.md](docs/deploy-azure.it.md).

**Aggiornare l'app online:** applica la modifica in locale, esegui test e build, crea il pacchetto con `.\scripts\publish.ps1`, poi carica il nuovo `artifacts/homemanager.zip` da Kudu **Deployments → Quick Deploy** (oppure con `az webapp deploy`). Le migrazioni EF Core pendenti vengono applicate automaticamente al successivo avvio in produzione; segreti e database restano invariati. Procedura completa nella guida deploy, sezione 7.

## Endpoint API

| Metodo | Rotta | Descrizione |
|---|---|---|
| POST | `/api/auth/register` | Crea un account ed effettua il login |
| POST | `/api/auth/login` | Login (cookie HttpOnly) |
| POST | `/api/auth/logout` | Logout |
| GET | `/api/auth/me` | Utente corrente |
| GET | `/api/houses` | Case dell'utente corrente |
| POST | `/api/houses` | Crea una casa (chi la crea diventa owner) |
| GET | `/api/houses/{id}` | Dettagli casa e membri |
| POST | `/api/houses/{id}/invitations` | Crea un invito (solo owner) |
| POST | `/api/houses/join` | Entra in una casa con il codice invito |
| GET | `/api/houses/{houseId}/chores` | Faccende di una casa |
| POST | `/api/houses/{houseId}/chores` | Crea una faccenda (titolo, note, scadenza, ripetizione, priorità) |
| GET | `/api/houses/{houseId}/chores/{choreId}` | Dettagli faccenda |
| PUT | `/api/houses/{houseId}/chores/{choreId}` | Modifica i campi di una faccenda |
| POST | `/api/houses/{houseId}/chores/{choreId}/status` | Sposta una faccenda tra "da fare" e "in corso" |
| POST | `/api/houses/{houseId}/chores/{choreId}/complete` | Segna come fatta; le faccende ripetute passano alla scadenza successiva |
| DELETE | `/api/houses/{houseId}/chores/{choreId}` | Elimina una faccenda |
| GET | `/api/houses/{houseId}/shopping-items` | Lista della spesa di una casa (prima i prodotti da comprare) |
| POST | `/api/houses/{houseId}/shopping-items` | Aggiungi un prodotto (nome, quantità facoltativa) |
| GET | `/api/houses/{houseId}/shopping-items/{itemId}` | Dettagli prodotto della lista |
| POST | `/api/houses/{houseId}/shopping-items/{itemId}/toggle` | Cambia lo stato "comprato" |
| DELETE | `/api/houses/{houseId}/shopping-items/{itemId}` | Elimina un prodotto dalla lista |
| DELETE | `/api/houses/{houseId}/shopping-items/purchased` | Rimuove tutti i prodotti comprati |
| GET | `/api/houses/{houseId}/finance-entries` | Entrate e uscite di una casa (prima le date più recenti) |
| POST | `/api/houses/{houseId}/finance-entries` | Registra un'entrata o un'uscita (tipo, importo, descrizione, categoria, data facoltativa; di default oggi) |
| GET | `/api/houses/{houseId}/finance-entries/{entryId}` | Dettaglio di un movimento |
| DELETE | `/api/houses/{houseId}/finance-entries/{entryId}` | Elimina un movimento |
| GET | `/api/agenda/chores?days=7` | Faccende in scadenza entro N giorni in tutte le case dell'utente |

### Errori

Gli errori di business contengono un codice stabile e indipendente dalla lingua, più un messaggio inglese di ripiego:

```json
{ "code": "invitation_expired", "message": "Invitation has expired." }
```

Gli errori di validazione usano `validation_failed` con una lista di problemi codificati:

```json
{
  "code": "validation_failed",
  "message": "One or more validation errors occurred.",
  "errors": [{ "code": "email_already_used", "message": "Email 'x@y.z' is already taken." }]
}
```

Il client web traduce i codici; i codici sconosciuti ricadono su `message`. La validazione del modello di ASP.NET Core mantiene il dizionario standard `errors`, le cui voci sono anch'esse codici (`required`, `email_invalid`, `length_invalid`).

## Sviluppo con JetBrains Rider

1. Apri `HomeManager.slnx` con Rider (*File → Open*).
2. Al primo avvio scegli la licenza **Non-commercial use** (gratuita per progetti personali).
3. Se il runtime Node non viene rilevato: *Settings → Languages & Frameworks → Node.js* → `C:\Program Files\nodejs\node.exe`.
4. Per eseguire:
   - **API**: tasto destro sul progetto `HomeManager.Api` → *Run* (usa il profilo `https`, porta 7261).
   - **Web**: apri `web/package.json` e usa il triangolino accanto allo script `dev` (porta 5173).
   - Per avviarli insieme: crea una run configuration **Compound** che include entrambe.
5. Database: *Database* tool window → `+` → *Data Source* → **SQLite** → file `src\HomeManager.Api\App_Data\homemanager.dev.db`.
6. Migrazioni EF Core: *Tools → EF Core* oppure da terminale con `dotnet tool run dotnet-ef ...`.

## Test

I test di integrazione avviano la vera API in memoria, con un database SQLite privato: non toccano mai il file del database di sviluppo locale.

```bash
dotnet test HomeManager.slnx
```

Cosa viene verificato:

- **Auth**: registrazione e login, email duplicata, password errata, logout, `401` per richieste anonime.
- **Case**: la casa creata appartiene a chi la crea, ingresso con codice invito, inviti solo per l'owner, codici monouso, `404` per chi non è membro.
- **Faccende**: creazione e validazione, modifica da parte di qualsiasi membro, priorità e stato di avanzamento, avanzamento della ricorrenza al completamento, storico completamenti, ordinamento per scadenza, eliminazione.
- **Agenda**: filtro per finestra temporale, faccende in ritardo, isolamento tra case, `days` non valido, autenticazione richiesta.
- **Lista della spesa**: creazione e validazione dei prodotti, cambio dello stato "comprato" e ordinamento, accesso condiviso per qualsiasi membro, svuota comprati, eliminazione, `404` per chi non è membro.
- **Conti di casa**: creazione dei movimenti con categoria e validazione, ordinamento per data decrescente, accesso condiviso per qualsiasi membro, eliminazione, `404` per chi non è membro.

## Lingua

L'interfaccia è disponibile in **italiano** e **inglese**. La lingua scelta viene salvata in `localStorage` (`homeManager.locale`) e resta valida dopo un ricaricamento o un nuovo accesso.

- Il selettore IT / EN compare nelle pagine di login e registrazione, nella dashboard e nella pagina di gestione delle case, dove serve anche a correggere una preferenza salvata per errore.
- Alla prima visita la lingua viene ricavata dal browser, con l'inglese come ripiego.
- I testi sono in `web/src/i18n/locales/it.ts` e `web/src/i18n/locales/en.ts`; date e numeri seguono le regole `it-IT` / `en-GB`.
- Per aggiungere un testo, inserisci la chiave in entrambi i file.

## Stato del progetto

- [x] Scaffolding solution, API, frontend
- [x] EF Core + DbContext collegato a SQLite
- [x] Autenticazione e gestione case (API)
- [x] Schermate frontend (login, dashboard, casa, gestione case)
- [x] Faccende
- [x] Home con blocchi In ritardo, Oggi e Prossimi 7 giorni (tutte / in corso)
- [x] Interfaccia bilingue (italiano / inglese)
- [x] Test di integrazione backend
- [x] Ricorrenze delle faccende (nessuna / giornaliera / settimanale / mensile)
- [x] Modifica delle faccende, priorità e stati
- [x] Lista faccende con filtri, ricerca e ordinamento
- [x] Build di produzione: frontend servito dall'API, migrazioni all'avvio, guida deploy Azure
- [x] Deploy online su Azure (App Service F1 + SQLite su storage persistente, 0 €/mese)
- [x] Lista della spesa condivisa (aggiungi con quantità facoltativa, segna come comprato, svuota comprati, elimina)
- [x] Navigazione a sezioni della casa (In scadenza / Faccende / Spesa / Conti), pagina dedicata di gestione case e atterraggio intelligente dopo il login
- [x] Conti di casa: entrate e uscite con categorie (predefinite o personalizzate), filtri separati per mese, anno e categoria, nome di chi inserisce, ordinamento per data o importo e totali del mese e dell'anno che seguono il filtro per categoria
- [ ] Appuntamenti e viste calendario (rimandati: i telefoni hanno già un calendario)
- [x] PWA installabile (manifest, icone, shell in cache che copre il cold start)
- [ ] Notifiche
- [ ] Statistiche

Piano dettagliato, decisioni e tappe: [docs/roadmap.it.md](docs/roadmap.it.md).

## Convenzioni

- Tutto il codice sorgente (identificatori, commenti, XML docs) è scritto in **inglese**.
- La documentazione è mantenuta in due versioni sincronizzate: `README.md` (inglese) e `README.it.md` (italiano).
