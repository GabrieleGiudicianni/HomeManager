# HomeManager — Roadmap

> 🇬🇧 English version: [roadmap.md](roadmap.md)

Nota di progetto scritta **prima dell'inizio dello sviluppo**: è il riferimento per l'idea, le opzioni tecniche e le tappe. Le sezioni dalla 1 alla 7 sono l'originale, lasciato com'era; stato e decisioni si aggiornano man mano che il progetto avanza.

## Stato

| Fase | Contenuto | Stato |
|---|---|---|
| 1 | Preparazione: repository GitHub, solution .NET, Vue 3 + TypeScript + Vite | ✅ Completata |
| 2 | Fondamenta: database, autenticazione, permessi di accesso | ✅ Completata (con backend C#, vedi decisioni) |
| 3 | Prima versione utilizzabile: login, casa, codice invito, dashboard, faccende | ✅ Completata |
| 4 | Calendario: impegni, scadenze, ricorrenze e promemoria | ⏸️ Parziale e rimandata (fatte le ricorrenze, mancano appuntamenti e promemoria) |
| 5 | Esperienza mobile: responsive, PWA installabile, prova su iPhone | ⏳ Da fare (prossima) |
| 6 | Pubblicazione: hosting, sicurezza, condivisione con la compagna | ✅ Completata (online su Azure a 0 €/mese) |
| 7 | Evoluzione: notifiche, spese, lista della spesa, statistiche | 🚧 In corso (lista della spesa fatta; restano notifiche, spese, statistiche) |

Fase in corso: la **fase 7 (evoluzione)** è iniziata con la lista della spesa condivisa, mentre la fase 5 (esperienza mobile) resta da fare. La pubblicazione è completata: l'app è online su Azure App Service F1 (Italy North) con Azure SQL free tier (France Central, Auto-pause, overage billing disabilitato). La sottoscrizione è stata portata a Pay-As-You-Go così i tier sempre gratuiti continuano senza scadenza; deploy, aggiornamenti e monitoraggio dei costi sono documentati in [deploy-azure.it.md](deploy-azure.it.md). Prossimo passo: manifest e icone PWA, installazione su iPhone e notifiche.

Aggiunte non previste dal piano, già realizzate: interfaccia bilingue italiano/inglese, agenda delle scadenze a 7 giorni, codici d'errore tradotti dal client, schede di sezione nella casa (Faccende / Spesa / Casa).

## Decisioni

- **Backend C# (opzione B)** invece di Supabase: è la stack professionale del proprietario, il costo principale è l'hosting e non il codice. Il documento consigliava Supabase; la scelta è stata fatta consapevolmente.
- **Calendario rimandato**: tutti i telefoni hanno già un calendario. La priorità va alla gestione di casa e faccende, che è ciò che l'app deve fare meglio dei calendari esistenti.
- **Niente assegnatari**: le faccende sono condivise, tutti i membri della casa le vedono e possono svolgerle. Nessun riepilogo per persona; l'assegnatario è stato rimosso dal modello.
- **Priorità e stato separati**: `Priority` (bassa, normale, alta) guida ordinamento ed evidenza; `Status` ha solo "da fare" e "in corso". "Completata" resta derivata dallo storico dei completamenti (`ChoreCompletions`), che conserva chi e quando: così una faccenda ricorrente torna da sola tra le cose da fare e le statistiche future (settimana, mese, anno) hanno già i dati. Uno stato "fatto" salvato duplicherebbe la verità e romperebbe la riapertura delle ricorrenze.
- **Ricorrenze semplici**: nessuna, giornaliera, settimanale, mensile. Niente RRULE se non servirà davvero.
- **Ricorrenze da semplificare (feedback)**: la gestione delle faccende ripetitive è ancora macchinosa; più avanti servono scorciatoie come "salta questa volta", "fatta in anticipo" e intervalli personalizzati.
- **Tempo reale**: per ora gli aggiornamenti si vedono ricaricando la pagina. Per due persone è sufficiente; polling o SignalR solo se diventerà fastidioso.
- **Promemoria su iPhone**: funzionano solo con la PWA installata (iOS 16.4+), quindi dipendono dalla fase 5.
- **Autenticazione**: email e password con cookie HttpOnly, non magic link (sulle PWA iOS lo storage è separato da Safari).
- **Lista della spesa**: lista semplice e condivisa per casa, senza assegnatari; ogni prodotto ha nome, quantità facoltativa come testo libero e stato "comprato". Qualsiasi membro può aggiungere, segnare come comprato (toggle), svuotare i comprati o eliminare prodotti. La modifica di un prodotto è stata lasciata fuori per mantenere l'interfaccia minimale; eliminare e reinserire basta.
- **Interfaccia a sezioni della casa**: dentro una casa le funzioni sono divise in schede semplici (Faccende / Spesa / Casa) invece di un menu a tendina o una sidebar, così sul telefono tutto resta raggiungibile con un tocco. Le spese per ora non sono implementate di proposito.
- **Hosting: Azure App Service F1 + Azure SQL free tier** (con Auto-pause): tier sempre gratuiti, obiettivo 0 €/mese, stessa stack SQL Server senza migrare il database. Il prezzo sono i cold start (app scaricata dopo ~20 minuti di inattività, SQL in pausa dopo 15 minuti), i limiti mensili gratuiti (60 minuti CPU/giorno su F1, 100.000 vCore-secondi/mese su SQL) e niente dominio personalizzato su F1. Deploy eseguito: SQL in France Central, App Service in Italy North (in France Central la quota F1 era 0; le due risorse possono stare in regioni diverse). La sottoscrizione Azure free è stata portata a Pay-As-You-Go perché il credito di 30 giorni scade; F1 e il free tier SQL restano sempre gratuiti e il database SQL gratuito è configurato con **Overage billing: Disabled**, così al limite mensile va in pausa fino al mese successivo invece di addebitare. Piano: monitorare il consumo reale (2–3 sessioni brevi al giorno sono sicure; a ogni risveglio si paga una coda di auto-pause di ~15 minuti) prima di decidere se passare a un piano superiore (SQL Basic ~5 $/mese o B1 ~13 $/mese) o restare gratis. Passi in [deploy-azure.it.md](deploy-azure.it.md).

## 1. L'idea: come dovrebbe funzionare

### Faccende domestiche
- Elenco delle attività da svolgere.
- Assegnazione a una persona (scartata: le faccende sono condivise tra tutti i membri).
- Scadenze, priorità e ricorrenze.
- Stato dell'attività: da fare, in corso, completata.

### Impegni e calendario
- Appuntamenti personali e condivisi.
- Scadenze domestiche, come bollette e manutenzioni.
- Vista giornaliera, settimanale e mensile.
- Promemoria per gli eventi importanti.

### Dashboard principale
- Cosa bisogna fare oggi.
- Prossime scadenze.
- Attività in ritardo.
- Riepilogo delle attività di entrambi.

L'aspetto fondamentale è che le informazioni siano **condivise in tempo reale**: se uno dei due completa una faccenda o modifica un appuntamento, l'altro vede subito l'aggiornamento.

## 2. Account, utenti e gestione delle case

Avevamo previsto una struttura flessibile, per non limitarci alla sola casa attuale.

- Ogni persona ha il proprio account.
- Una persona può creare una nuova *Casa*.
- La casa genera un codice d'invito da condividere con l'altra persona.
- Chi riceve il codice può unirsi alla casa.
- Ogni utente può appartenere a più case, eventualmente con persone e dati differenti.
- Le attività e gli appuntamenti sono associati alla casa corretta, evitando che i dati si mescolino.

In questo modo, in futuro potrai utilizzare la stessa app anche per una seconda abitazione o per organizzare altri spazi condivisi.

## 3. Le possibili tecnologie

### Opzione A — Vue 3 + Supabase (consigliata nel documento)

**Sviluppo semplice, gestione online già pronta**

- Frontend con Vue 3, TypeScript e Vite.
- Supabase per database PostgreSQL, autenticazione e sincronizzazione.
- GitHub per versionamento e backup del codice.
- Hosting statico per pubblicare la web app.

**Vantaggio:** non devi sviluppare da zero login, API e gestione del database. Puoi iniziare gratuitamente, rispettando i limiti dei servizi.

### Opzione B — Vue 3 + backend C# (scelta)

**Maggiore controllo e coerenza con le competenze professionali**

- Frontend Vue 3.
- Backend ASP.NET Core Web API.
- Entity Framework Core e SQL Server o PostgreSQL.
- Autenticazione e autorizzazioni implementate nel backend.

**Vantaggio:** architettura più personalizzabile e riutilizzabile per progetti futuri. Richiede però più lavoro, soprattutto per hosting, sicurezza e manutenzione.

### Opzione C — Vue 3 + Firebase

**Alternativa cloud orientata alle applicazioni interattive**

- Frontend Vue 3.
- Firebase Authentication.
- Firestore per i dati e gli aggiornamenti in tempo reale.
- Hosting e servizi Google.

**Vantaggio:** buona integrazione tra autenticazione, database e notifiche. Il modello NoSQL richiede però di progettare diversamente i dati rispetto a un database relazionale.

Il documento consigliava **Vue 3 + TypeScript + Supabase + GitHub**, soprattutto per arrivare velocemente a un'app funzionante senza costi iniziali obbligatori. La scelta effettiva è stata l'opzione B.

## 4. Come pubblicarla e utilizzarla

### Web app responsive
Un unico progetto per computer, tablet e telefono, con interfaccia adattata alle dimensioni dello schermo.

### PWA installabile
Su iPhone si aggiunge alla schermata Home da Safari, con un'icona e un'esperienza simile a un'app. Non serve pubblicarla sull'App Store.

### Accesso da qualsiasi luogo
I dati sono online e sincronizzati. Entrambi potete utilizzare l'app anche se siete collegati a reti differenti.

### Hosting: cloud oppure server di casa?

| Soluzione | Pro | Contro |
|---|---|---|
| Cloud gratuito | Accesso semplice ovunque, poca manutenzione | Limiti del piano gratuito |
| PC di casa | Controllo maggiore sui dati | PC sempre acceso, rete, sicurezza e configurazione necessarie |
| VPS personale | Controllo completo e disponibilità continua | Costi e manutenzione |

Per iniziare sceglieremmo il cloud gratuito. Potrai sempre rivalutare un server personale in seguito, senza necessariamente cambiare frontend.

## 5. Funzionalità aggiuntive per il futuro

Non servono tutte nella prima versione, ma possiamo predisporre una struttura che le supporti.

- **Notifiche e promemoria:** avvisi per scadenze, attività assegnate e appuntamenti.
- **Ricorrenze automatiche:** pulizie settimanali, bollette mensili e manutenzioni periodiche.
- **Spese domestiche:** registrazione delle spese, suddivisione e riepiloghi mensili.
- **Lista della spesa:** lista condivisa, elementi aggiunti e prodotti acquistati.
- **Statistiche:** distribuzione delle faccende e riepiloghi delle attività svolte.
- **Più utenti e permessi:** gestione di altre case, membri e livelli di accesso.

## 6. Il piano di sviluppo

1. **Preparazione:** recuperare l'accesso a GitHub, creare il repository e configurare Vue 3, TypeScript e Vite.
2. **Fondamenta:** creare il progetto Supabase, autenticazione, database e permessi di accesso.
3. **Prima versione utilizzabile:** login, creazione della casa, codice d'invito, dashboard e gestione delle faccende.
4. **Calendario:** impegni, scadenze, ricorrenze e promemoria.
5. **Esperienza mobile:** design responsive, installazione PWA e test su iPhone.
6. **Pubblicazione:** hosting, verifica della sicurezza e condivisione con la tua compagna.
7. **Evoluzione:** notifiche, spese, lista della spesa e altre funzioni in base alle necessità reali.

## 7. Da dove ripartire concretamente

La prima decisione è scegliere l'approccio tecnico:

- **Supabase:** semplifica e velocizza lo sviluppo, riducendo l'infrastruttura da gestire.
- **Backend C# personale:** offre maggiore controllo, ma richiede più lavoro.

La scelta è ricaduta sul **backend C# personale**, per coerenza con le competenze professionali e per il controllo completo su autenticazione, dati e autorizzazioni.
