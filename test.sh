#!/usr/bin/env bash
# Runs every test: .NET (unit + integration) and Angular.
# --skip-integration skips the tests that need Docker (Category=Integration).
set -euo pipefail
cd "$(dirname "$0")"

cd backend
if [[ "${1:-}" == "--skip-integration" ]]; then
  dotnet test --solution VenueBookings.slnx -- --filter-not-trait "Category=Integration" --ignore-exit-code 8
else
  dotnet test --solution VenueBookings.slnx
fi

cd ../web
[[ -d node_modules ]] || npm ci
npm test -- --watch=false

echo "All tests passed."
