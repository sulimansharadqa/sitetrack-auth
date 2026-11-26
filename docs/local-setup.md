# SiteTrack Local Setup

## 1. Prerequisites & First-Time Hook Setup
- .NET 10 SDK (`SiteTrack.slnx`)
- PostgreSQL instance
- Run the one-time setup script right after cloning so Git blocks accidental direct commits to `dev`/`main`, build artifacts, and secret leaks locally:
  - Windows (PowerShell): `.\scripts\setup-dev.ps1`
  - macOS / Linux (Bash): `./scripts/setup-dev.sh`

## 2. Configure App Settings & User Secrets
Store local secrets inside `dotnet user-secrets` (from `SiteTrack.API/`) or an ignored `appsettings.Local.json` (never put real passwords into tracked `appsettings.Development.json`!):
- `ConnectionStrings:DefaultConnection`
- `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpirationMinutes`
- `SeedUsers:DefaultPassword`
- `SmtpSettings` (`Host`, `Port`, `Username`, `Password`, `FromEmail`, `FromName`)

## 3. Apply Database Migrations & Run API
```bash
dotnet build SiteTrack.slnx
dotnet ef database update --project SiteTrack.Infra --startup-project SiteTrack.API
dotnet run --project SiteTrack.API
```

## 4. Development URLs
When running with `ASPNETCORE_ENVIRONMENT=Development` (`http://localhost:5101`, or `https://localhost:7234` with the `https` launch profile):
- **Swagger UI:** `/` (`http://localhost:5101/`)
- **Hangfire Dashboard:** `/hangfire` (`http://localhost:5101/hangfire`)

## 5. Branching, PR Commands & Partial Work
- Always branch from **`dev`** (`git checkout dev && git pull origin dev && git checkout -b feature/<issue-number>-<short-name>`) and open Pull Requests targeting **`dev`** (never `main` — `main` only accepts `dev -> main` release PRs from the repo owner).
- `/sync` (or `update branch`): merges the latest `dev` into your PR branch automatically.
- `retry` (or `/review`): re-runs **SiteTrack Reviewer** checks.
- **Partial PRs (`Refs #<id>`) vs Draft PRs:** Open a **Draft PR** when your work is not ready to merge yet. Use `Refs #<id>` (instead of `Closes #<id>`) only when merging completed partial work so the shared issue stays open and returns to **In Progress** for teammates instead of moving to **Done**.
