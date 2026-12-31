# SiteTrack — Construction Workflow & Monitoring System

<div align="center">

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-Web%20API-5C2D91?style=for-the-badge&logo=dotnet&logoColor=white)](https://learn.microsoft.com/en-us/aspnet/core/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-EF%20Core%2010-4169E1?style=for-the-badge&logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![Hangfire](https://img.shields.io/badge/Hangfire-1.8.25-00A86B?style=for-the-badge)](https://www.hangfire.io/)
[![JWT Auth](https://img.shields.io/badge/Auth-JWT%20Bearer%20%2B%20BCrypt-000000?style=for-the-badge&logo=jsonwebtokens&logoColor=white)](https://jwt.io/)
[![Swagger](https://img.shields.io/badge/OpenAPI-Swagger%20UI-85EA2D?style=for-the-badge&logo=swagger&logoColor=black)](https://swagger.io/)

[![Architecture](https://img.shields.io/badge/Architecture-Onion%20(Core%20%7C%20Infra%20%7C%20API)-0F172A?style=flat-square)](#system-architecture)
[![Validation](https://img.shields.io/badge/Validation-FluentValidation%2012.2-1E293B?style=flat-square)](https://docs.fluentvalidation.net/)
[![PDF Export](https://img.shields.io/badge/PDF%20Export-QuestPDF%202026.9-DC2626?style=flat-square)](https://www.questpdf.com/)
[![Excel Export](https://img.shields.io/badge/Excel%20Export-ClosedXML%200.105-16A34A?style=flat-square)](https://closedxml.readthedocs.io/)
[![Email](https://img.shields.io/badge/SMTP-MailKit%205.1-EA580C?style=flat-square)](https://github.com/jstedfast/MailKit)

</div>

**SiteTrack** is a web app built with **ASP.NET Core 10**, **Angular** and **PostgreSQL** to replace fragmented construction site communication (WhatsApp photo threads, phone calls, and paper task logs) with a structured, auditable workflow system.

---

## Table of Contents

- [Project Overview](#project-overview)
- [Team Members & Ownership](#team-members--ownership)
- [Tech Stack & Dependencies](#tech-stack--dependencies)
- [Setup & Configuration](#setup--configuration)
- [Running the Backend](#running-the-backend)
- [Running the Frontend](#running-the-frontend)
- [Screenshots](#screenshots)
- [API & Developer Endpoints](#api--developer-endpoints)
- [System Architecture](#system-architecture)
- [Domain Workflows & State Machines](#domain-workflows--state-machines)
- [Database Schema & ERD](#database-schema--erd)
- [Role-Based Access Control (RBAC)](#role-based-access-control-rbac)
- [Git & CI Workflow](#git--ci-workflow)

---

## Project Overview

Construction companies running multiple concurrent building sites need real-time visibility into task progress, daily site conditions, defect (snag) remediation, and project documentation. SiteTrack centralizes these operations behind a role-enforced REST API:

- **Accounts & Staff Management (`FR-01`, `FR-02`, `FR-05`, `FR-06`):** Admin-only staff provisioning (no public sign-up), BCrypt password hashing, JWT Bearer authentication, profile updates with photo upload, and account activation/deactivation.
- **Projects & Membership Isolation (`FR-07`–`FR-10`):** Project CRUD with server-side pagination, search, filtering, sorting, cover photo upload, many-to-many `ProjectMember` assignment, and strict `403 Forbidden` isolation for non-members.
- **Tasks & Service-Layer State Machine (`FR-11`–`FR-15`):** Phase-organized tasks (`ToDo`, `InProgress`, `InReview`, `Done`, `Blocked`) with enforced transition rules, overdue detection, cross-project `"My Tasks"` view, and threaded task comments.
- **Daily Site Reports (`FR-16`, `FR-17`):** One report per project, author, and date (enforced at both service and PostgreSQL unique-index levels) with weather, worker count, work summary, problems, and `1`–`6` uploaded photos (`<= 2 MB` each).
- **Snags / Defect Tracking (`FR-18`–`FR-20`):** Defect logging with severity (`Minor`, `Major`, `Critical`) and initial photo, manager assignment with due date, assignee fix with required after-photo, and manager verification or reopening with reason.
- **Versioned Project Documents (`FR-21`):** PDF and image document uploads categorized by type; uploading a file with an existing name automatically increments `Version` while preserving previous revisions.
- **In-App & Email Notifications (`FR-22`, `FR-23`):** Persistent in-app notifications with unread counter and MailKit SMTP delivery for task assignments, task review submissions, task returns/blocks, snag assignments, and snag reopenings.
- **Hangfire Background Jobs (`FR-24`):** PostgreSQL-backed recurring jobs for daily overdue task reminders, daily missing report reminders, and weekly manager project summaries, plus Admin-only manual trigger endpoints and a protected `/hangfire` dashboard.
- **Dashboard & Report Exports (`FR-25`–`FR-28`):** Role-scoped KPIs, 8-week task velocity and open-snag-by-severity chart feeds, plus project progress report exports to **PDF** (QuestPDF) and **Excel** (ClosedXML).
- **Audit Logging (`Section 10.1` Extra Credit):** Queryable `AuditLog` trail recording role changes, account deactivation, project creation/updates/status changes, membership changes, task approvals/returns, and snag verifications/reopenings.

---

## Team Members & Ownership

| Team Member | GitHub | Assigned Entities | Owned Requirements | Primary Backend Contributions |
| --- | --- | --- | --- | --- |
| **Suliman Sharadgah** *(Lead)* | [@sulimansharadqa](https://github.com/sulimansharadqa) | `Project`, `ProjectTask`, `ProjectDocument` | `FR-07`, `FR-09`, `FR-10`, `FR-11`, `FR-12`, `FR-13`, `FR-15`, `FR-21`, Sec 4, Sec 5.1, Sec 8–9 | Onion Architecture solution, Projects CRUD/pagination/sorting/status, Tasks CRUD & Table 5.1 state machine, Document auto-versioning, `PageResult<T>`, Swagger/OpenAPI XML docs, EF migrations, `docs/erd.png`, CI/Git hooks |
| **Hashem Sawan** | [@HashemSawan4](https://github.com/HashemSawan4) | `User`, `Role`, `ProjectMember` | `FR-01`, `FR-02`, `FR-05`, `FR-06`, `FR-08`, Sec 2 | Admin user management, JWT authentication, BCrypt hashing, profile & photo upload, `LocalFileStorageService`, many-to-many `ProjectMember` management & `403` isolation |
| **Abdulrahman Jarrah** | [@Abd-alrahman02](https://github.com/Abd-alrahman02) | `TaskComment`, `DailyReport`, `AuditLog` | `FR-14`, `FR-16`, `FR-17`, Sec 4 (20 Reports), Sec 10.1 (`AuditLog`) | Task comments thread & admin moderation, Daily site reports (`1`–`6` photos, unique constraint, timeline), `BaseController`, Extra-credit `AuditLog` entity, service, `AppExceptions`, `GlobalExceptionHandler`, and filtered endpoint |
| **Mohammad Malkawi** | [@Mlkawi2](https://github.com/Mlkawi2) | `Snag`, `Notification` | `FR-18`, `FR-19`, `FR-20`, `FR-22`–`FR-28`, Sec 5.2, Sec 6.2 | Snags module & Table 5.2 state machine, In-app notifications & unread count, `MailKitEmailService`, Hangfire recurring jobs & `/hangfire` Admin auth filter, Dashboard KPIs/charts, QuestPDF & ClosedXML report exports |

---

## Tech Stack & Dependencies

| Layer | Technology / Package | Version | Purpose |
| --- | --- | --- | --- |
| **Runtime** | .NET | `net10.0` | Target framework across Core, Infra, and API |
| **Web API** | ASP.NET Core | `10.0.16` | REST controllers, `IExceptionHandler`, `ProblemDetails`, CORS |
| **Database & ORM** | PostgreSQL + `Npgsql.EntityFrameworkCore.PostgreSQL` | `10.0.4` | Code-First relational persistence, migrations, `jsonb` photo URLs |
| **Authentication** | `Microsoft.AspNetCore.Authentication.JwtBearer` + `BCrypt.Net-Next` | `10.0.16` / `4.2.0` | Stateless HMAC-SHA256 JWT tokens and BCrypt password hashing |
| **Validation** | `FluentValidation` + `FluentValidation.DependencyInjectionExtensions` | `12.2.0` | Request DTO validation wired to `GlobalExceptionHandler` |
| **Background Jobs** | `Hangfire.AspNetCore` + `Hangfire.PostgreSql` | `1.8.25` / `1.21.1` | Persistent recurring job scheduling and `/hangfire` dashboard |
| **API Docs** | `Swashbuckle.AspNetCore` + `Microsoft.AspNetCore.OpenApi` | `10.3.1` / `10.0.16` | Swagger UI with XML comments and JWT `"Bearer"` Authorize button |
| **Email** | `MailKit` | `5.1.0` | Async SMTP email delivery |
| **Reports** | `QuestPDF` & `ClosedXML` | `2026.9.2` / `0.105.1` | Project progress export to PDF and `.xlsx` |

---

## Setup & Configuration

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- [PostgreSQL](https://www.postgresql.org/download/) (14 or newer, running locally or in Docker)
- EF Core CLI tools (for manual migration commands):
  ```bash
  dotnet tool install --global dotnet-ef
  ```
- Optional: A local/sandbox SMTP inbox such as [smtp4dev](https://github.com/rnwood/smtp4dev) (default `localhost:2525`) or [Mailtrap](https://mailtrap.io/) to inspect outgoing notification emails.
- IDE (optional): Visual Studio 2022/2026 with the **ASP.NET and web development** workload, or VS Code with C# Dev Kit.

---

### Step 1: Clone the Repository & Enable Git Safety Hooks

Run the one-time setup script right after cloning. It configures `.githooks` locally (preventing accidental direct commits/pushes to `dev` or `main` and blocking build/secret artifacts) and verifies your `.NET` SDK and `user-secrets` status.

**Windows (PowerShell):**
```powershell
git clone https://github.com/sulimansharadqa/sitetrack-02.git
cd sitetrack-02
.\scripts\setup-dev.ps1
```

**macOS / Linux / Git Bash (Bash):**
```bash
git clone https://github.com/sulimansharadqa/sitetrack-02.git
cd sitetrack-02
./scripts/setup-dev.sh
```

---

### Step 2: Database Setup (PostgreSQL)

Ensure PostgreSQL is running and create a target database (or let EF Core create it on first migration if the configured user has `CREATEDB` privileges):

```sql
CREATE DATABASE "SiteTrackDb";
```

> [!NOTE]
> `SiteTrack.API/Program.cs` executes `await db.Database.MigrateAsync()` automatically on startup, which applies all migrations and runs `DbInitializer` seeding. You can also apply migrations manually before running the API:
> ```bash
> dotnet ef database update --project backend/SiteTrack.Infra --startup-project backend/SiteTrack.API
> ```

---

### Step 3: Secrets Configuration

> [!CAUTION]
> **Never commit real connection strings, JWT keys, SMTP passwords, or seed passwords** to `appsettings.json`, `appsettings.Development.json`, or any tracked file. Use [`backend/SiteTrack.API/appsettings.Example.json`](backend/SiteTrack.API/appsettings.Example.json) as a reference template.

#### Required Configuration Keys

| Key | Description | Example / Notes |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | PostgreSQL connection string | `Host=localhost;Port=5432;Database=SiteTrackDb;Username=postgres;Password=YOUR_DB_PASSWORD` |
| `Jwt:Key` | **Base64-encoded** 256-bit (32+ byte) HMAC-SHA256 signing key | Decoded via `Convert.FromBase64String(...)` in `AuthService` and `Program.cs` |
| `Jwt:Issuer` | Token issuer claim | `SiteTrack.API` |
| `Jwt:Audience` | Token audience claim | `SiteTrack.Client` |
| `Jwt:ExpirationMinutes` | Token lifetime in minutes | `480` |
| `SeedUsers:DefaultPassword` | Password assigned to seeded demo accounts on first startup | Required by `DbInitializer.SeedUsersAsync` |
| `SmtpSettings:Host` | SMTP server hostname (optional; emails skip gracefully if omitted) | `localhost` (for `smtp4dev`) or `sandbox.smtp.mailtrap.io` |
| `SmtpSettings:Port` | SMTP server port | `2525` |
| `SmtpSettings:Username` | SMTP username (optional for unauthenticated local `smtp4dev`) | Your SMTP username |
| `SmtpSettings:Password` | SMTP password | Your SMTP password |
| `SmtpSettings:FromEmail` | Sender address for notification emails | `noreply@sitetrack.local` |
| `Cors:AllowedOrigins` | Allowed frontend origins (defaults to `localhost:4200`, `localhost:8080`, `127.0.0.1:8080`) | Array of origin URLs |
| `Frontend:BaseUrl` | Address used in password reset links (optional) | `http://localhost:4200` |

> [!IMPORTANT]
> **`Jwt:Key` Must Be Valid Base64:** `AuthService.cs` and `Program.cs` decode `Jwt:Key` using `Convert.FromBase64String(...)`. Passing a plain-text string instead of Base64 will throw a `FormatException` at login or token validation. Generate a valid 256-bit Base64 key using one of the commands below.

#### Option A — `dotnet user-secrets` (Recommended)

`SiteTrack.API.csproj` is pre-configured with `<UserSecretsId>dcb630da-4136-4194-8ebd-030994bf39bf</UserSecretsId>`. Run these commands from the repository root:

**PowerShell:**
```powershell
# Generate a valid 256-bit Base64 JWT key
$bytes = New-Object byte[] 32
[System.Security.Cryptography.RandomNumberGenerator]::Fill($bytes)
$jwtKey = [Convert]::ToBase64String($bytes)

dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=SiteTrackDb;Username=postgres;Password=YOUR_DB_PASSWORD" --project backend/SiteTrack.API
dotnet user-secrets set "Jwt:Key" "$jwtKey" --project backend/SiteTrack.API
dotnet user-secrets set "Jwt:Issuer" "SiteTrack.API" --project backend/SiteTrack.API
dotnet user-secrets set "Jwt:Audience" "SiteTrack.Client" --project backend/SiteTrack.API
dotnet user-secrets set "Jwt:ExpirationMinutes" "480" --project backend/SiteTrack.API
dotnet user-secrets set "SeedUsers:DefaultPassword" "YOUR_LOCAL_SEED_PASSWORD" --project backend/SiteTrack.API

# Optional: SMTP settings (e.g. smtp4dev or Mailtrap)
dotnet user-secrets set "SmtpSettings:Host" "localhost" --project backend/SiteTrack.API
dotnet user-secrets set "SmtpSettings:Port" "2525" --project backend/SiteTrack.API
dotnet user-secrets set "SmtpSettings:FromEmail" "noreply@sitetrack.local" --project backend/SiteTrack.API
dotnet user-secrets set "SmtpSettings:Username" "YOUR_SMTP_USERNAME" --project backend/SiteTrack.API
dotnet user-secrets set "SmtpSettings:Password" "YOUR_SMTP_PASSWORD" --project backend/SiteTrack.API
```

**Bash:**
```bash
# Generate a valid 256-bit Base64 JWT key
JWT_KEY=$(openssl rand -base64 32)

dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=SiteTrackDb;Username=postgres;Password=YOUR_DB_PASSWORD" --project backend/SiteTrack.API
dotnet user-secrets set "Jwt:Key" "$JWT_KEY" --project backend/SiteTrack.API
dotnet user-secrets set "Jwt:Issuer" "SiteTrack.API" --project backend/SiteTrack.API
dotnet user-secrets set "Jwt:Audience" "SiteTrack.Client" --project backend/SiteTrack.API
dotnet user-secrets set "Jwt:ExpirationMinutes" "480" --project backend/SiteTrack.API
dotnet user-secrets set "SeedUsers:DefaultPassword" "YOUR_LOCAL_SEED_PASSWORD" --project backend/SiteTrack.API

# Optional: SMTP settings
dotnet user-secrets set "SmtpSettings:Host" "localhost" --project backend/SiteTrack.API
dotnet user-secrets set "SmtpSettings:Port" "2525" --project backend/SiteTrack.API
dotnet user-secrets set "SmtpSettings:FromEmail" "noreply@sitetrack.local" --project backend/SiteTrack.API
dotnet user-secrets set "SmtpSettings:Username" "YOUR_SMTP_USERNAME" --project backend/SiteTrack.API
dotnet user-secrets set "SmtpSettings:Password" "YOUR_SMTP_PASSWORD" --project backend/SiteTrack.API
```

#### Option B — Ignored `appsettings.Local.json`

As an alternative to `user-secrets`, you can copy [`backend/SiteTrack.API/appsettings.Example.json`](backend/SiteTrack.API/appsettings.Example.json) to `backend/SiteTrack.API/appsettings.Local.json` (excluded by `.gitignore`) if you load it locally, or keep all secrets in `dotnet user-secrets` so they work seamlessly across both Visual Studio and CLI runs.

---

## Running the Backend

### Option 1: Visual Studio (2022 / 2026)

1. Open **`backend/SiteTrack.slnx`** in Visual Studio (`File` → `Open` → `Project/Solution`).
2. In **Solution Explorer**, right-click **`SiteTrack.API`** and choose **Set as Startup Project**.
3. *(If you have not configured secrets via CLI yet)* Right-click **`SiteTrack.API`** → **Manage User Secrets**, paste the JSON structure from [`backend/SiteTrack.API/appsettings.Example.json`](backend/SiteTrack.API/appsettings.Example.json), and fill in your local PostgreSQL connection string, Base64 `Jwt:Key`, `SeedUsers:DefaultPassword`, and SMTP values.
4. In the top toolbar launch profile dropdown, select **`http`** (`http://localhost:5101`) or **`https`** (`https://localhost:7234;http://localhost:5101`).
5. Press **`F5`** (Start Debugging) or **`Ctrl+F5`** (Start Without Debugging).
   - Visual Studio builds `SiteTrack.slnx`, applies pending EF Core migrations, seeds initial data, starts the Hangfire server, and launches Kestrel.
6. Open your browser to **`http://localhost:5101/`** (or **`https://localhost:7234/`**) to access Swagger UI.

---

### Option 2: Windows PowerShell

From the repository root:

```powershell
# 1. Restore & build the solution
dotnet restore backend/SiteTrack.slnx
dotnet build backend/SiteTrack.slnx --no-restore

# 2. (Optional) Apply migrations explicitly (Program.cs also runs MigrateAsync on startup)
dotnet ef database update --project backend/SiteTrack.Infra --startup-project backend/SiteTrack.API

# 3. Run the API (Development environment)
dotnet run --project backend/SiteTrack.API --launch-profile http
```

> [!TIP]
> Pass `--launch-profile https` if you want both `https://localhost:7234` and `http://localhost:5101` active (ensure `dotnet dev-certs https --trust` has been run once on your machine).

---

### Option 3: Bash (Linux / macOS / Git Bash)

From the repository root:

```bash
# 1. Restore & build the solution
dotnet restore backend/SiteTrack.slnx
dotnet build backend/SiteTrack.slnx --no-restore

# 2. (Optional) Apply migrations explicitly
dotnet ef database update --project backend/SiteTrack.Infra --startup-project backend/SiteTrack.API

# 3. Run the API (Development environment)
dotnet run --project backend/SiteTrack.API --launch-profile http
```

---

## Running the Frontend

Needs Node.js 22.22+, 24.15+ or 26, and `npm install -g @angular/cli@22`.

Trust the local certificate once, then start the backend with the `https` profile:

```powershell
dotnet dev-certs https --trust
dotnet run --project backend/SiteTrack.API --launch-profile https
```

In a second terminal:

```powershell
cd frontend
npm install
ng serve
```

Open http://localhost:4200. Demo logins: `admin@sitetrack.demo`, `manager1@sitetrack.demo`, `engineer1@sitetrack.demo`, with the password from your `SeedUsers:DefaultPassword` user secret.

The service worker (installable app, offline banner) only runs in a production build:

```powershell
ng build
$env:PORT = "4200"
npm run serve:ssr:frontend
```

---

## Register and Password Reset

- `/register` creates a Site Engineer account. Passwords are hashed with BCrypt.
- `/forgot-password` emails a reset link. It works once and expires after 15 minutes. Only a hash of the token is stored.
- To see the emails locally, run `smtp4dev` and set the `SmtpSettings` keys above.
- `/tasks/my` is the page a Site Engineer sees after signing in. Visitors who are not signed in go to `/login`.

---

## Screenshots

Taken with the seed data.

### Desktop

<table>
  <tr>
    <td align="center" valign="top"><img src="docs/screenshots/desktop/login.png" alt="Sign in" width="420"><br>Sign in</td>
    <td align="center" valign="top"><img src="docs/screenshots/desktop/dashboard.png" alt="Dashboard" width="420"><br>Dashboard</td>
  </tr>
  <tr>
    <td align="center" valign="top"><img src="docs/screenshots/desktop/projects.png" alt="Projects" width="420"><br>Projects</td>
    <td align="center" valign="top"><img src="docs/screenshots/desktop/project-overview.png" alt="Project overview" width="420"><br>Project overview</td>
  </tr>
  <tr>
    <td align="center" valign="top"><img src="docs/screenshots/desktop/board.png" alt="Task board" width="420"><br>Task board</td>
    <td align="center" valign="top"><img src="docs/screenshots/desktop/snags.png" alt="Snags" width="420"><br>Snags</td>
  </tr>
  <tr>
    <td align="center" valign="top"><img src="docs/screenshots/desktop/daily-reports.png" alt="Daily reports" width="420"><br>Daily reports</td>
    <td align="center" valign="top"><img src="docs/screenshots/desktop/documents.png" alt="Documents" width="420"><br>Documents</td>
  </tr>
</table>

### Mobile

<table>
  <tr>
    <td align="center" valign="top"><img src="docs/screenshots/mobile/my-tasks.png" alt="My tasks" width="200"><br>My tasks</td>
    <td align="center" valign="top"><img src="docs/screenshots/mobile/task-detail.png" alt="Task" width="200"><br>Task</td>
    <td align="center" valign="top"><img src="docs/screenshots/mobile/snag-detail.png" alt="Snag" width="200"><br>Snag</td>
    <td align="center" valign="top"><img src="docs/screenshots/mobile/daily-report-form.png" alt="New daily report" width="200"><br>New daily report</td>
  </tr>
</table>

---

## API & Developer Endpoints

When running with `ASPNETCORE_ENVIRONMENT=Development`:

| Service | `http` Profile | `https` Profile | Notes |
| --- | --- | --- | --- |
| **Swagger UI** | `http://localhost:5101/` | `https://localhost:7234/` | OpenAPI spec at `/swagger/v1/swagger.json` |
| **Hangfire Dashboard** | `http://localhost:5101/hangfire` | `https://localhost:7234/hangfire` | Admin-only (see auth options below) |
| **Uploaded Media** | `http://localhost:5101/uploads/...` | `https://localhost:7234/uploads/...` | Served from `wwwroot/uploads/` |

### Authorizing in Swagger UI

1. Call `POST /api/auth/login` with an active account's email and password.
2. Copy the `token` string from the response.
3. Click the **Authorize** button in Swagger UI, paste the JWT token into the Bearer input, and click **Authorize**.

### Accessing the Hangfire Dashboard (`/hangfire`)

`HangfireAdminAuthorizationFilter` restricts `/hangfire` to authenticated **Admin** users and supports three mechanisms:
1. **Browser Query + Session Cookie (Easiest for Browser):** Navigate to `http://localhost:5101/hangfire?access_token=<ADMIN_JWT_TOKEN>`. On valid Admin JWT verification, the filter sets a 30-minute `HttpOnly` cookie (`SiteTrack.Hangfire.Auth` scoped to `/hangfire`) so subsequent dashboard clicks work without repeating the query parameter.
2. **Existing `SiteTrack.Hangfire.Auth` Cookie** (within the 30-minute window).
3. **`Authorization: Bearer <ADMIN_JWT_TOKEN>`** HTTP header.

### Controller Route Overview

<details>
<summary><strong>Click to expand all 15 API Controllers & Route Groups</strong></summary>

| Controller | Base Route | Key Capabilities |
| --- | --- | --- |
| `AuthController` | `/api/auth` | `POST /login`, `/register`, `/forgot-password`, `/reset-password` (`[AllowAnonymous]`) |
| `UsersController` | `/api/users` | Admin user CRUD, search, role change, status toggle; `me/profile`, `me/profile/photo`, `me/change-password` |
| `RolesController` | `/api/roles` | Admin-only `GET` list of roles with their ids |
| `ProjectsController` | `/api/projects` | Paginated/filtered/sorted project list, detail, create, update, `PATCH /{id}/status`, `POST /upload-cover`, delete |
| `ProjectMembersController` | `/api/projects/{projectId}/members` | List, add, and remove project members |
| `TasksController` | `/api/tasks` & `/api/projects/{projectId}/tasks` | Task CRUD, `GET /api/tasks/my`, `POST /{id}/transition` (+ `/start`, `/review`, `/approve`, `/return`, `/block`, `/unblock`) |
| `TaskCommentsController` | `/api` | `GET`/`POST /tasks/{taskId}/comments`, `PATCH`/`DELETE /comments/{commentId}`, `GET /admin/task-comments` |
| `DailyReportsController` | `/api` | `POST`/`GET /projects/{projectId}/daily-reports`, `GET /projects/{projectId}/daily-reports/{reportId}`, `GET /daily-reports/my/today` |
| `SnagsController` | `/api/snags` & `/api/projects/{projectId}/snags` | List/log snags, `GET /my`, `GET /{id}`, `POST /{id}/assign`, `/mark-fixed`, `/verify`, `/reopen` |
| `ProjectDocumentsController` | `/api/projects/{projectId}/documents` | List versioned documents, upload new document or new version |
| `NotificationsController` | `/api/notifications` | List notifications, `GET /unread-count`, `PATCH /{id}/read`, `PATCH /read-all` |
| `DashboardController` | `/api/dashboard` | Role-scoped `GET /kpis` and `GET /charts` |
| `ReportsController` | `/api/reports` | `GET /projects/{projectId}/pdf` (QuestPDF) and `GET /projects/{projectId}/excel` (ClosedXML) |
| `AdminJobsController` | `/api/admin/jobs` | Admin-only manual triggers: `POST /trigger-overdue-check`, `/trigger-missing-reports`, `/trigger-weekly-summary` |
| `AuditLogsController` | `/api/audit-logs` | Admin-only paginated & filtered audit log query (`GET /api/audit-logs`) |

</details>

---

## System Architecture

SiteTrack follows **Onion Architecture** across three projects inside `backend/SiteTrack.slnx`, ensuring domain entities, contracts, and validation rules in `SiteTrack.Core` remain free of infrastructure and framework coupling.

```mermaid
flowchart TB
    subgraph Client["API Consumers & Operators"]
        REST["REST Clients / Swagger UI"]
        AdminBrowser["Admin Browser (/hangfire)"]
    end

    subgraph API["SiteTrack.API (Presentation & Host)"]
        Controllers["15 Thin Controllers\n(Primary Constructors + BaseController)"]
        Middleware["GlobalExceptionHandler\n(RFC-7807 ProblemDetails)"]
        AuthZ["JWT Bearer Auth + CORS\n+ HangfireAdminAuthorizationFilter"]
        Swagger["Swashbuckle OpenAPI\n(XML Docs + JWT Bearer)"]
    end

    subgraph Infra["SiteTrack.Infra (Persistence, Services & Jobs)"]
        Services["14 Domain Services\n(State Machines, RBAC Guards, Exports)"]
        Repos["10 EF Core Repositories"]
        DbCtx["AppDbContext + DbInitializer\n(MigrateAsync + Idempotent Seeding)"]
        Jobs["Hangfire Recurring Jobs\n(OverdueTasks, MissingDailyReport, WeeklySummary)"]
        Storage["LocalFileStorageService\n(wwwroot/uploads)"]
        Email["MailKitEmailService\n(SMTP Client)"]
    end

    subgraph Core["SiteTrack.Core (Domain & Contracts)"]
        Entities["11 Entities + 5 Enums"]
        DTOs["DTO Records + Static Mappings"]
        Validators["FluentValidation Validators"]
        Abstractions["Repository & Service Interfaces\n+ Domain Exceptions"]
    end

    subgraph External["External Infrastructure"]
        PG[("PostgreSQL\nApp Data + Hangfire Storage")]
        SMTP["SMTP Server\n(Mailtrap / smtp4dev)"]
        Disk["Local File System\n(wwwroot/uploads/)"]
    end

    REST --> AuthZ --> Middleware --> Controllers
    AdminBrowser --> AuthZ
    Controllers --> Services
    Services --> Repos
    Services --> Storage
    Services --> Email
    Jobs --> Services
    Jobs --> DbCtx
    Repos --> DbCtx
    DbCtx --> PG
    Jobs --> PG
    Email --> SMTP
    Storage --> Disk

    API --> Infra
    API --> Core
    Infra --> Core
```

### Repository Layout

```text
sitetrack-02/
├── backend/
│   ├── SiteTrack.slnx                      # .NET 10 solution file
│   ├── SiteTrack.Core/                     # Domain layer (no infra dependencies)
│   │   ├── DTOs/                           # Request/response records grouped by module
│   │   ├── Entities/                       # EF Core domain entities
│   │   ├── Enums/                          # ProjectStatus, TaskStatus, TaskPriority, SnagStatus, SnagSeverity
│   │   ├── Exceptions/                     # Domain exceptions mapped to HTTP status codes
│   │   ├── Mappings/                       # Explicit static Entity <-> DTO mapping extensions
│   │   ├── Repository/                     # Repository interfaces
│   │   ├── Service/                        # Service interfaces
│   │   └── Validators/                     # FluentValidation AbstractValidator<T> classes
│   ├── SiteTrack.Infra/                    # Infrastructure & business logic implementations
│   │   ├── BackgroundJobs/                 # OverdueTasksJob, MissingDailyReportJob, WeeklySummaryJob
│   │   ├── Data/                           # AppDbContext, DbInitializer, EntityTypeConfigurations
│   │   ├── Migrations/                     # EF Core PostgreSQL migrations
│   │   ├── Repository/                     # Npgsql / EF Core repository implementations
│   │   ├── Service/                        # Service implementations, MailKit, QuestPDF, ClosedXML
│   │   └── Storage/                        # LocalFileStorageService (2 MB limit, extension allowlist)
│   └── SiteTrack.API/                      # ASP.NET Core Web API host
│       ├── Controllers/                    # 15 API controllers
│       ├── Middleware/                     # GlobalExceptionHandler, HangfireAdminAuthorizationFilter
│       ├── Properties/launchSettings.json  # http (5101) & https (7234) profiles
│       ├── Program.cs                      # DI, JWT, Swagger, Hangfire, CORS, Startup MigrateAsync
│       ├── appsettings.Example.json        # Non-secret configuration template
│       └── appsettings.json                # Base non-secret configuration
├── docs/
│   ├── erd.png                             # PostgreSQL ERD exported from pgAdmin
│   └── local-setup.md                      # Quick local setup & branching reference
├── scripts/
│   ├── setup-dev.ps1                       # Windows PowerShell hook & secrets check script
│   └── setup-dev.sh                        # macOS / Linux / Git Bash hook & secrets check script
├── .githooks/                              # Local pre-commit & pre-push safety hooks
└── .github/                                # Issue templates, PR template, CI workflows
```

---

## Domain Workflows & State Machines

All entity state transitions are **enforced in the service layer** (`TaskService` and `SnagService`). Clients cannot mutate status properties directly; invalid transitions return `400 Bad Request` (`DomainValidationException` / `BadRequestException`), and mutations on `Completed` projects are rejected.

### Task Lifecycle (Section 5.1)

```mermaid
stateDiagram-v2
    [*] --> ToDo : Create (Project Manager)\n[Notify Assignee]
    ToDo --> InProgress : Start (Assignee)
    InProgress --> InReview : Send for Review (Assignee)\n[Notify Project Manager]
    InReview --> Done : Approve (Project Manager)\n[Set CompletedAt + Update Progress]
    InReview --> InProgress : Return (Project Manager)\n[Reason Required + Notify Assignee]
    ToDo --> Blocked : Block (Assignee / PM)\n[Reason Required + Notify Manager]
    InProgress --> Blocked : Block (Assignee / PM)\n[Reason Required + Notify Manager]
    Blocked --> InProgress : Unblock (Project Manager)
    Done --> [*] : Final State
```

> [!IMPORTANT]
> - A **Site Engineer** can never transition a task to `Done` directly.
> - Any task past its `DueDate` whose status is not `Done` is surfaced as **Overdue** (`IsOverdue = true`).

### Snag (Defect) Lifecycle (Section 5.2)

```mermaid
stateDiagram-v2
    [*] --> Open : Log Snag (Any Project Member / Admin)\n[Initial Photo Required <= 2 MB]
    Open --> Assigned : Assign (Project Manager / Admin)\n[Member Validation + DueDate + Notify Assignee]
    Assigned --> Fixed : Mark Fixed (Assignee / Admin)\n[AfterPhoto Required <= 2 MB]
    Fixed --> Closed : Verify & Close (Project Manager / Admin)\n[Set ClosedAt]
    Fixed --> Assigned : Reopen (Project Manager / Admin)\n[Reason Required + Notify Assignee]
    Closed --> [*] : Final State
```

### Notification & Hangfire Background Pipeline

```mermaid
flowchart LR
    subgraph Events["Real-Time Domain Events"]
        E1["Task Created / Sent for Review / Returned / Blocked"]
        E2["Snag Assigned / Reopened"]
    end

    subgraph Jobs["Hangfire Recurring Jobs (PostgreSQL Storage)"]
        J1["OverdueTasksJob\nDaily 08:00 UTC\n(Active Projects)"]
        J2["MissingDailyReportJob\nDaily 18:00 UTC\n(Active Projects)"]
        J3["WeeklySummaryJob\nSunday 07:00 UTC\n(Active Projects -> PM)"]
        Manual["Admin Manual Triggers\nPOST /api/admin/jobs/trigger-*"]
    end

    subgraph Delivery["Notification Channels"]
        InApp["INotificationService\n(PostgreSQL Notifications Table)"]
        SMTP["MailKitEmailService\n(SMTP Inbox / Mailtrap / smtp4dev)"]
    end

    E1 --> InApp
    E1 --> SMTP
    E2 --> InApp
    E2 --> SMTP
    Manual --> J1 & J2 & J3
    J1 --> InApp & SMTP
    J2 --> InApp & SMTP
    J3 --> SMTP
```

---

## Database Schema & ERD

The PostgreSQL schema is managed via **EF Core Code-First Migrations** (`SiteTrack.Infra/Migrations/`) and automatically applied at startup via `await db.Database.MigrateAsync()` in `Program.cs`, followed by idempotent seeding in `DbInitializer`.

![SiteTrack Database ERD](docs/erd.png)

### Enforced Database Rules & Invariants

| Rule / Constraint | Implementation |
| --- | --- |
| **UTC Timestamps** | All `DateTime` columns and query filters are normalized to UTC |
| **Monetary Precision** | `Project.Budget` is stored as `decimal(18,2)` |
| **Unique Project Code** | Unique index on `Project.Code` |
| **One Daily Report per Day** | Unique composite index on `DailyReport (ProjectId, AuthorId, ReportDate)` |
| **Document Versioning** | Unique composite index on `ProjectDocument (ProjectId, Name, Version)` |
| **Many-to-Many Membership** | `ProjectMember` join entity linking `Project` and `User` with `ProjectRole` |
| **Task Query Performance** | Composite index on `ProjectTask (ProjectId, Status, DueDate)` |

### Startup Seed Data (`DbInitializer`)

On first run (when tables are empty), `AppDbContext` seeds realistic data using `SeedUsers:DefaultPassword` from configuration/User Secrets:
- **3 Roles:** `Admin`, `Project Manager`, `Site Engineer`
- **7 Users:** 1 Admin, 2 Project Managers, 4 Site Engineers
- **3 Projects:** `Al-Noor Residential Complex` (`Active`), `Amman Rotana Tower` (`Active`), `Petra Logistics Hub` (`Planning`)
- **43 Tasks** across all statuses (`ToDo`, `InProgress`, `InReview`, `Done`, `Blocked`, including overdue items)
- **20 Daily Reports** with photo references, **15 Snags** across all statuses, **7 Project Documents** (including multi-version files), and sample **Notifications**.

---

## Role-Based Access Control (RBAC)

All permissions are enforced at both the **ASP.NET Core Controller (`[Authorize]`)** and **Service** layers, including project membership checks (`403 Forbidden` for non-members) and `Completed` project read-only enforcement.

| Action | Site Engineer | Project Manager | Admin |
| --- | --- | --- | --- |
| Log in & edit own profile | Yes | Yes | Yes |
| View projects | Member projects only | Own projects | All |
| Create/edit projects & manage members | No | Own projects | All |
| Create, edit, assign tasks | No | Own projects | All |
| Change status of a task | Own tasks only (up to `InReview`) | Own projects (all statuses) | All |
| Submit a daily report | Member projects | Own projects | No (`403`) |
| Log a snag | Member projects | Own projects | All |
| Mark an assigned snag as fixed | Own snags | Own snags | All |
| Assign, verify, close a snag | No | Own projects | All |
| Upload project documents | Member projects | Own projects | All |
| Manage users and roles | No | No | Yes |
| Dashboard KPIs & charts | Own tasks & snags | Own projects | Full |
| Export PDF / Excel reports | No | Own projects | All |

---

## Git & CI Workflow

- **Branching Model:** Create issue-scoped branches from `dev` (e.g., `feature/<issue>-<slug>`, `fix/<issue>-<slug>`) and open Pull Requests targeting **`dev`**. Only repository release PRs merge `dev` → `main`.
- **Automated Checks:** GitHub Actions workflows enforce branch protection (`main-push-guard.yml`), conflict checks (`pr-conflict-guard.yml`), PR build/review gates (`pr-review.yml`), and GitHub Project board synchronization (`project-board-sync.yml`).
- For detailed day-to-day setup and PR conventions, see [`docs/local-setup.md`](docs/local-setup.md).
