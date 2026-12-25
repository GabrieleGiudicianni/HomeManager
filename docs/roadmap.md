# HomeManager — Roadmap

> 🇮🇹 Italian version: [roadmap.it.md](roadmap.it.md)

Project note written **before development started**: it is the reference for the idea, the technical options and the milestones. Sections 1 to 7 are the original, left as they were; status and decisions are updated as the project progresses.

## Status

| Phase | Content | Status |
|---|---|---|
| 1 | Preparation: GitHub repository, .NET solution, Vue 3 + TypeScript + Vite | ✅ Done |
| 2 | Foundations: database, authentication, access permissions | ✅ Done (with a C# backend, see decisions) |
| 3 | First usable version: login, house, invitation code, dashboard, chores | ✅ Done |
| 4 | Calendar: appointments, deadlines, recurrences and reminders | ⏸️ Partial and postponed (recurrences done, appointments and reminders missing) |
| 5 | Mobile experience: responsive, installable PWA, test on iPhone | 🚧 In progress (installable PWA with cached shell; test on iPhone pending) |
| 6 | Publishing: hosting, security, sharing with the partner | ✅ Done (online on Azure at 0 €/month) |
| 7 | Evolution: notifications, expenses, shopping list, statistics | 🚧 In progress (shopping list and household money done; notifications and statistics pending) |

Current phase: **phase 7 (evolution)** started with the shared shopping list; phase 5 (mobile experience) is almost done (installable PWA with cached shell, iPhone test pending). Publishing is complete: the app is online on Azure App Service F1 (Italy North) with a SQLite database file on the App Service persistent storage (`/home/data/homemanager.db`), at 0 €/month and with no database quota or auto-pause. The subscription remains Pay-As-You-Go so the always-free F1 tier keeps running with no expiry; deployment, backups, update workflow and cost monitoring are documented in [deploy-azure.md](deploy-azure.md). Next: test the PWA on iPhone and add notifications.

Additions that were not planned, already done: Italian/English interface, a 7-day deadline agenda, error codes translated by the client, operational house section tabs (Upcoming / Chores / Shopping / Money) with a dedicated house management page, smart post-login landing, household money tracking (income and expenses with categories, date, editing, filters and monthly/yearly totals), SQLite database on App Service persistent storage (replacing Azure SQL free tier), installable PWA with a cached app shell and cold-start notice.

## Decisions

- **C# backend (option B)** instead of Supabase: it is the owner's professional stack, and the main cost is hosting rather than code. The note recommended Supabase; the choice was made deliberately.
- **Calendar postponed**: every phone already has a calendar. The priority goes to house and chore management, which is what the app must do better than existing calendars.
- **No assignees**: chores are shared, every house member sees them and can do them. No per-person summary; the assignee was removed from the model.
- **Priority and state are separate**: `Priority` (low, normal, high) drives ordering and highlighting; `Status` only has "to do" and "in progress". "Completed" stays derived from the completion history (`ChoreCompletions`), which keeps who and when: that way a recurring chore returns to the to-do list by itself and future statistics (week, month, year) already have their data. A stored "done" state would duplicate the truth and break the reopening of recurrences.
- **Simple recurrences**: none, daily, weekly, monthly. No RRULE unless it is really needed.
- **Recurrences to be simplified (feedback)**: managing repetitive chores is still clunky; later we need shortcuts such as "skip this time", "done early" and custom intervals.
- **Real time**: for now updates appear after reloading the page. For two people that is enough; polling or SignalR only if it becomes annoying.
- **Reminders on iPhone**: they only work with the installed PWA (iOS 16.4+), so they depend on phase 5.
- **Authentication**: email and password with an HttpOnly cookie, not magic links (on iOS PWAs storage is separate from Safari).
- **Shopping list**: simple shared list per house, no assignees; each item has a name, an optional free-text quantity and a purchased flag. Any member can add, mark as purchased (toggle), clear purchased items or delete items. Editing an item was left out to keep the UI minimal; delete and re-add covers it.
- **Sectioned house UI**: inside a house the operational features are split into simple tabs (Upcoming / Chores / Shopping / Money) instead of a dropdown or sidebar, so everything stays reachable with one tap on a phone. House management (members, invitations, creating or joining a house) lives on a dedicated Houses page opened from the header button (labelled "Houses"), keeping the house tabs actionable and the house page clean. After login, a user with a single house lands directly on it, a user with no houses lands on house management, and a user with several houses lands on the dashboard with the agenda across all of them. The active tab is kept in the URL query (`?tab=...`) so a refresh, the back button or a shared link reopen the same section, and the tab bar sticks to the top while scrolling.
- **Mobile ergonomics**: on small screens form fields use 16px text so iOS Safari does not zoom in on focus, primary touch targets (check buttons, tabs, small actions) are at least 44px tall, the shopping list shows one compact row per item with a tap on the whole row to toggle it and a trash icon to delete it, chore cards keep only the check button and the start/stop action visible with edit and delete inside a "⋯" menu, and the money form opens from a "+ New entry" button with the monthly totals at the top of the section.
- **Household money**: each entry is either an income or an expense with a positive amount, a free-text description, a category and an entry date. Type and amount are kept apart instead of signed amounts so the totals stay simple and the UI can show income and expenses in different colors. The entry date defaults to today but can be changed in the form, so past expenses and bills can be recorded with the right date. Each entry can be edited (same form and `PUT` endpoint) or deleted, and also shows the name of the member who added it and its category. Categories are chosen from a dropdown with common defaults (stored as language-neutral keys and translated in the UI) plus an option to create a custom category; every category used by an entry is also available in the category filter. Budgets and recurring entries were left out for now: fast data entry matters more, and a free-text description is enough to recognize an entry. Entries are filtered on the client with separate month, year and category dropdowns and sorted by date or amount; the income, expense and balance totals for the selected month sit at the top of the section and the totals for the whole selected year at the bottom, both following the category filter. Amounts are stored with two decimals in euros, and the amount field accepts both Italian and English notation (`1.234,50`, `1234.50`, `12,5`) while invalid amounts show a message under the field.
- **Hosting: Azure App Service F1 + SQLite on persistent storage**: the app was first deployed with Azure SQL free tier (serverless, Auto-pause, 100,000 vCore-seconds/month, overage billing disabled). Real metrics showed that the fixed 15-minute auto-pause tail costs at least ~600 vCore-seconds per wake-up, so the monthly quota covers only about 4–5 separate wakes per day: too tight for two people using the app daily, with the risk of the database pausing until the next month. Since the data was still trial data, the app was moved to a SQLite file in App Service persistent storage (`/home/data/homemanager.db`): still entirely on Azure, always 0 €/month, no vCore quota and no auto-pause, with SQLite in rollback-journal mode (`PRAGMA journal_mode=DELETE`) so the database stays a single file on network storage and backups are complete, and with a manual backup procedure. The Azure free account was upgraded to Pay-As-You-Go (Basic support plan) because its 30-day credit expires; F1 remains always-free, with cold starts after ~20 minutes of inactivity, 60 CPU minutes/day and 1 GB storage (1 GB RAM) and no custom domain. Steps in [deploy-azure.md](deploy-azure.md).
- **Installable PWA with cached shell**: a small custom service worker is generated at build time with no extra dependency. It precaches the shell, hashed assets, manifest and icons, shows the cached shell immediately on navigation (so a cold start shows the app and the startup notice instead of a blank page) and refreshes it in the background; API requests are never cached. Icons are generated by `scripts/generate-pwa-icons.ps1`; installing from iPhone Safari adds the app to the Home screen with its own icon.

## 1. The idea: how it should work

### Household chores
- List of tasks to do.
- Assignment to a person (dropped: chores are shared by all members).
- Deadlines, priorities and recurrences.
- Task state: to do, in progress, completed.

### Appointments and calendar
- Personal and shared appointments.
- Household deadlines, such as bills and maintenance.
- Daily, weekly and monthly views.
- Reminders for important events.

### Main dashboard
- What must be done today.
- Upcoming deadlines.
- Overdue tasks.
- Summary of both people's tasks.

The key point is that information is **shared in real time**: when one of the two completes a chore or changes an appointment, the other sees the update immediately.

## 2. Accounts, users and house management

We planned a flexible structure, so as not to be limited to the current house.

- Every person has their own account.
- A person can create a new *House*.
- The house generates an invitation code to share with the other person.
- Whoever receives the code can join the house.
- Every user can belong to several houses, possibly with different people and data.
- Tasks and appointments are associated with the right house, so data does not mix.

This way, in the future the same app can also be used for a second home or to organize other shared spaces.

## 3. Possible technologies

### Option A — Vue 3 + Supabase (recommended in the note)

**Simple development, online management already in place**

- Frontend with Vue 3, TypeScript and Vite.
- Supabase for the PostgreSQL database, authentication and synchronization.
- GitHub for versioning and code backup.
- Static hosting to publish the web app.

**Advantage:** you do not have to build login, API and database management from scratch. You can start for free, within the limits of the services.

### Option B — Vue 3 + C# backend (chosen)

**More control and consistency with professional skills**

- Vue 3 frontend.
- ASP.NET Core Web API backend.
- Entity Framework Core and SQL Server or PostgreSQL.
- Authentication and authorization implemented in the backend.

**Advantage:** a more customizable architecture, reusable for future projects. It does require more work, especially for hosting, security and maintenance.

### Option C — Vue 3 + Firebase

**Cloud alternative oriented to interactive applications**

- Vue 3 frontend.
- Firebase Authentication.
- Firestore for data and real-time updates.
- Hosting and Google services.

**Advantage:** good integration between authentication, database and notifications. The NoSQL model, however, requires designing data differently from a relational database.

The note recommended **Vue 3 + TypeScript + Supabase + GitHub**, especially to reach a working app quickly without mandatory initial costs. The actual choice was option B.

## 4. How to publish and use it

### Responsive web app
A single project for computer, tablet and phone, with an interface adapted to the screen size.

### Installable PWA
On iPhone it is added to the Home screen from Safari, with an icon and an app-like experience. It does not need to be published on the App Store.

### Access from anywhere
Data is online and synchronized. Both of you can use the app even when connected to different networks.

### Hosting: cloud or home server?

| Solution | Pros | Cons |
|---|---|---|
| Free cloud | Simple access everywhere, little maintenance | Limits of the free plan |
| Home PC | More control over the data | PC always on, network, security and configuration required |
| Personal VPS | Full control and continuous availability | Costs and maintenance |

To start we would choose the free cloud. You can always reconsider a personal server later, without necessarily changing the frontend.

## 5. Additional features for the future

They are not all needed in the first version, but we can prepare a structure that supports them.

- **Notifications and reminders:** alerts for deadlines, assigned tasks and appointments.
- **Automatic recurrences:** weekly cleaning, monthly bills and periodic maintenance.
- **Household expenses:** recording expenses, splitting them and monthly summaries.
- **Shopping list:** shared list, added items and purchased products.
- **Statistics:** distribution of chores and summaries of completed tasks.
- **More users and permissions:** managing other houses, members and access levels.

## 6. The development plan

1. **Preparation:** recover GitHub access, create the repository and configure Vue 3, TypeScript and Vite.
2. **Foundations:** create the Supabase project, authentication, database and access permissions.
3. **First usable version:** login, house creation, invitation code, dashboard and chore management.
4. **Calendar:** appointments, deadlines, recurrences and reminders.
5. **Mobile experience:** responsive design, PWA installation and testing on iPhone.
6. **Publishing:** hosting, security review and sharing with your partner.
7. **Evolution:** notifications, expenses, shopping list and other features based on real needs.

## 7. Where to restart concretely

The first decision is the technical approach:

- **Supabase:** simplifies and speeds up development, reducing the infrastructure to manage.
- **Personal C# backend:** offers more control, but requires more work.

The choice fell on the **personal C# backend**, for consistency with professional skills and for full control over authentication, data and authorization.
