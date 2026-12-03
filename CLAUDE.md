# Venue Bookings — agent guide

Event bookings for a single venue: coordinators manage room bookings Lead → Tentative → Confirmed →
Completed / Cancelled, with no double booking and no event over capacity. User story, rules and acceptance
criteria are in `README.md`.

## Stack

.NET 10 minimal APIs (`Identity.Api`, `Bookings.Api`) · EF Core 10 + PostgreSQL 17 · Angular 21 + PrimeNG 21
+ Font Awesome · xUnit v3 (Microsoft Testing Platform), Testcontainers, Vitest · Docker Compose + nginx.

## Commands

| Task | Command |
|---|---|
| Local secrets (once) | `./setup.ps1` (`bash setup.sh`) |
| Run everything | `docker compose up --build` → http://localhost:8080 |
| All tests | `./test.ps1` (`-SkipIntegration` without Docker) |
| .NET build / tests | `cd backend; dotnet build VenueBookings.slnx` / `dotnet test` |
| Angular | `cd web; npm start` · `npm test -- --watch=false` · `npm run lint` |
| New migration | from `backend/`: `dotnet ef migrations add <Name> --project src/VenueBookings.Infrastructure.Database --startup-project src/VenueBookings.DbSetup --output-dir Migrations` |

## Always

- English only: code, comments, commits, docs.
- Dependencies point to the Domain. Business rules live only in `VenueBookings.Domain`; repositories load
  and save; endpoints map HTTP. See `harness/architecture.md`.
- Each project registers its services in its own `DependencyInjection` class; `Program.cs` only composes.
- Test first for every rule; unit tests (`backend/tests/unit/`) with fakes and builders, integration tests
  (`backend/tests/integration/`) only where the database matters.
- Angular: plain CSS (no SCSS), one folder per feature under `src/app/features/` (shared pieces in
  `src/app/core/`), every feature lazy-loaded, and each component/service/guard in its own folder.
- Zero comments by default; one-line *why* only when counter-intuitive.
- Warnings are errors; package versions only in `Directory.Packages.props`.
- No secrets in versioned files; configuration is validated at start.
- Do not commit, push or create remote resources unless asked.
- Never change an existing test's expected behaviour without stating the rule that changed.

## Read before

| Doing | Read |
|---|---|
| Adding a class or deciding where code goes | `harness/architecture.md` |
| Naming anything, writing or reviewing code | `harness/conventions.md`, `harness/best-practices.md` |
| Writing tests | `harness/testing.md` |
| Branch, commit, PR, finishing a delivery | `harness/workflow.md` (definition of done) |
| Using a business term | `harness/domain-glossary.md` |
| Revisiting a big choice | `harness/decisions/` |
