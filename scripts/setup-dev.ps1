$ErrorActionPreference = "Stop"

$repoRoot = (git rev-parse --show-toplevel).Trim()
Set-Location $repoRoot

Write-Host "1. Enabling team Git safety hooks (.githooks)..."
git config core.hooksPath .githooks

Write-Host "2. Checking .NET SDK..."
$dotnetCmd = Get-Command dotnet -ErrorAction SilentlyContinue
if (-not $dotnetCmd) {
    Write-Warning ".NET SDK was not found on PATH. Install .NET 10 SDK before building backend/SiteTrack.slnx."
} else {
    $ver = (& dotnet --version).Trim()
    Write-Host "   Found .NET SDK $ver"
    Write-Host "3. Checking local dotnet user-secrets for SiteTrack.API..."
    $secretsOut = (& dotnet user-secrets list --project backend/SiteTrack.API 2>&1 | Out-String)
    if ($LASTEXITCODE -eq 0 -and $secretsOut -notmatch "No secrets configured") {
        Write-Host "   User secrets already configured for SiteTrack.API."
    } else {
        Write-Host "   No user secrets configured yet. Copy values safely (never put real passwords into git-tracked files):"
        Write-Host '   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=sitetrack;Username=postgres;Password=YOUR_PASSWORD" --project backend/SiteTrack.API'
        Write-Host '   dotnet user-secrets set "Jwt:Key" "REPLACE_WITH_AT_LEAST_32_CHARS_RANDOM_SECRET" --project backend/SiteTrack.API'
        Write-Host '   dotnet user-secrets set "SeedUsers:DefaultPassword" "REPLACE_WITH_DEV_SEED_PASSWORD" --project backend/SiteTrack.API'
    }
}

Write-Host ""
Write-Host "Setup complete! Local Git hooks will now:"
Write-Host "  - Prevent accidental commits or pushes directly on 'dev' or 'main'"
Write-Host "  - Block staging bin/, obj/, node_modules/, uploads/, .env, or credentials"
Write-Host "Development URLs (when running SiteTrack.API):"
Write-Host "  - Swagger UI:         http://localhost:5101/"
Write-Host "  - Hangfire Dashboard: http://localhost:5101/hangfire"
