#!/usr/bin/env bash
# Creates the local secrets once: .env for Docker Compose and user-secrets for running the projects from the IDE.
# Running it again keeps the values already in .env and only re-applies them to the user-secrets.
set -euo pipefail
cd "$(dirname "$0")"

random_secret() { head -c "$1" /dev/urandom | base64 | tr -d '=\n' | tr '+/' '-_'; }

JWT_SIGNING_KEY=""
POSTGRES_PASSWORD=""
POSTGRES_PORT=""
if [[ -f .env ]]; then
  # shellcheck disable=SC1091
  source .env
fi
JWT_SIGNING_KEY="${JWT_SIGNING_KEY:-$(random_secret 48)}"
POSTGRES_PASSWORD="${POSTGRES_PASSWORD:-$(random_secret 24)}"
POSTGRES_PORT="${POSTGRES_PORT:-5432}"

printf 'JWT_SIGNING_KEY=%s\nPOSTGRES_PASSWORD=%s\nPOSTGRES_PORT=%s\n' \
  "$JWT_SIGNING_KEY" "$POSTGRES_PASSWORD" "$POSTGRES_PORT" > .env
echo ".env is ready (git-ignored)."

connection_string="Host=localhost;Port=${POSTGRES_PORT};Database=venue_bookings;Username=venue_bookings;Password=${POSTGRES_PASSWORD}"
for api in VenueBookings.Identity.Api VenueBookings.Bookings.Api; do
  dotnet user-secrets set "Jwt:SigningKey" "$JWT_SIGNING_KEY" --project "backend/src/$api" > /dev/null
  dotnet user-secrets set "ConnectionStrings:VenueBookings" "$connection_string" --project "backend/src/$api" > /dev/null
done
dotnet user-secrets set "ConnectionStrings:VenueBookings" "$connection_string" --project backend/src/VenueBookings.DbSetup > /dev/null
echo "User-secrets set for both APIs and DbSetup."
