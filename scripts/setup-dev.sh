#!/usr/bin/env bash
set -euo pipefail

REPO_ROOT=$(git rev-parse --show-toplevel)
cd "$REPO_ROOT"

echo "1. Enabling team Git safety hooks (.githooks)..."
git config core.hooksPath .githooks
chmod +x .githooks/pre-commit .githooks/pre-push scripts/setup-dev.sh 2>/dev/null || true

echo "2. Checking .NET SDK..."
if ! command -v dotnet >/dev/null 2>&1; then
  echo "Warning: .NET SDK not found on PATH. Install .NET 10 SDK before building backend/SiteTrack.slnx." >&2
else
  echo "   Found .NET SDK $(dotnet --version)"
  echo "3. Checking local dotnet user-secrets for SiteTrack.API..."
  SECRETS_OUT=$(dotnet user-secrets list --project backend/SiteTrack.API 2>&1 || true)
  if [ -n "$SECRETS_OUT" ] && ! printf '%s' "$SECRETS_OUT" | grep -qi "No secrets configured"; then
    echo "   User secrets already configured for SiteTrack.API."
  else
    echo "   No user secrets configured yet. Configure locally without modifying tracked files:"
    echo '   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=sitetrack;Username=postgres;Password=YOUR_PASSWORD" --project backend/SiteTrack.API'
    echo '   dotnet user-secrets set "Jwt:Key" "REPLACE_WITH_AT_LEAST_32_CHARS_RANDOM_SECRET" --project backend/SiteTrack.API'
    echo '   dotnet user-secrets set "SeedUsers:DefaultPassword" "REPLACE_WITH_DEV_SEED_PASSWORD" --project backend/SiteTrack.API'
  fi
fi

echo ""
echo "Setup complete! Local Git hooks will now:"
echo "  - Prevent accidental commits or pushes directly on 'dev' or 'main'"
echo "  - Block staging bin/, obj/, node_modules/, uploads/, .env, or credentials"
echo "Development URLs (when running SiteTrack.API):"
echo "  - Swagger UI:         http://localhost:5101/"
echo "  - Hangfire Dashboard: http://localhost:5101/hangfire"
