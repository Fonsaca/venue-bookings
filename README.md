# Venue Bookings

Event bookings for a single venue: coordinators record and track bookings for the venue's rooms, from the
first lead to the finished event. The app refuses double bookings and events larger than the room.

Built as the technical test for **BallastLane**: a small full-stack app (.NET Web APIs + Angular) that is
presented live and then code-reviewed.

> **Status — delivery 3 of 3 in review:** coordinator accounts plus bookings: list with filters, day view,
> create, edit, status flow, cancel and delete, with the double-booking and capacity rules enforced by the
> domain. See [Deliveries](#deliveries).

## Contents

- [Context](#context)
- [User story](#user-story)
- [Business context](#business-context)
- [Requirements](#requirements)
- [Technologies](#technologies)
- [Architecture](#architecture)
- [How to run](#how-to-run)
- [Using the app](#using-the-app)
- [How to test](#how-to-test)
- [API documentation](#api-documentation)
- [Repository layout](#repository-layout)
- [Deliveries](#deliveries)

## Context

**The company.** BallastLane is a Boston-based custom software firm with nearshore teams. It builds and
augments products for FinTech, InsurTech, HealthTech, real estate, building tech and **hospitality**
clients, with workflow automation and AI as recurring themes.

**The domain.** The app mirrors their hospitality work: venue sales and event management, where a missed
double booking or an oversized event is caught only when the client shows up. One record type (booking)
plus users keeps the scope inside the brief while giving the business layer real rules to prove with tests:
no overlapping holds on a room, capacity, time rules and a status flow.

## User story

> As an **event coordinator** at a venue, I want to record and track bookings for our rooms from the first
> inquiry to the finished event, so that **no room is ever double-booked** and **every event fits the room
> it is in**.

Acceptance criteria: [C-1 to C-8](#acceptance-criteria).

## Business context

**The business.** A single venue that rents rooms for private events — a hotel, restaurant or event space
with a hall, a terrace and a meeting room. Clients are companies (conferences, dinners, launches) and
people (weddings, birthdays, graduations).

**The actor.** The **event coordinator** (events or sales manager) is back-office staff. Clients reach them
by web form, email or phone; the client never uses this app. It replaces the spreadsheet or paper calendar
where double bookings happen.

**The flow.**

| Real-world step | Who does what | Status in the app |
|---|---|---|
| Client asks "Is the Main Hall free on March 14 for 120 people?" | Coordinator records the request | **Lead** — an early request; several can compete for the same slot |
| Coordinator checks availability and holds the date while the client decides | Room is held | **Tentative** — now it blocks the room |
| Client signs the contract or pays the deposit | Booking is locked in | **Confirmed** |
| The event happens | — | **Completed** |
| Client gives up, or the venue releases the hold | — | **Cancelled** |

**Why a shared calendar.** A venue usually has 2–5 coordinators taking requests at the same time. Each
handles their own clients, but all book the same rooms: everyone sees which rooms are taken (room and time
under a "Reserved" banner), while the client's details stay with the coordinator who owns that client, who
is also the only one who changes the booking.

**The pain solved.** Double-booked rooms and events too big for the room. The app makes both impossible by
rule.

## Requirements

### Rooms (fixed list)

| Room | Capacity |
|---|---|
| Main Hall | 200 |
| Garden Terrace | 80 |
| Boardroom | 20 |

### Rules

| RG | Rule | Example |
|---|---|---|
| RG-1 | Register with name (1–100), email (trimmed, lowercased, unique, valid, ≤ 254), password 8–128 | `ANA@x.com` when `ana@x.com` exists → "email already registered" |
| RG-2 | Login by email + password; any wrong credential → one generic message | right email, wrong password → "invalid email or password" |
| RG-3 | Booking screens and operations only for logged users; session 60 min; Log out → login | anonymous opens Bookings → login |
| RG-4 | Booking: event name and client name (1–100), client email optional, room, date, start, end, guests (whole ≥ 1), notes (≤ 1000); starts as Lead | no event name → "event name is required" |
| RG-5 | Rooms come from the fixed list | unknown room → refused |
| RG-6 | End after start, same day, at least 30 minutes, venue local time | 10:00–10:20 → "minimum 30 minutes" |
| RG-7 | A booking cannot start in the past, on create or when moved | today 09:00 when it is 10:00 → refused |
| RG-8 | Guests ≤ room capacity | Boardroom, 21 guests → "Boardroom holds up to 20 guests" |
| RG-9 | No double booking: Tentative/Confirmed bookings of the same room cannot overlap; Leads don't block; back-to-back allowed | Main Hall 10–14 Confirmed; Tentative 13–15 → "Main Hall is reserved 10:00–14:00"; 14–16 → accepted |
| RG-10 | Lead → Tentative → Confirmed → Completed, forward skips allowed, no going back; Cancelled from any open status; Completed only after the end time | Confirmed → Tentative → refused |
| RG-11 | Others' rooms on hold show only room, date, time and "Reserved"; only the creator sees details and changes | Bruno sees "Main Hall, Mar 14, 10:00–14:00 — Reserved" |
| RG-12 | Delete only while Lead, with confirmation; afterwards Cancel keeps the record | delete a Confirmed booking → not offered |
| RG-13 | List of upcoming bookings by date and start; filters status, room, date range; day view per room | filter "Boardroom" → only Boardroom |
| RG-14 | First run on an empty store seeds two demo coordinators, the rooms and bookings in every status | fresh setup → log in → sample bookings |
| RG-15 | Password never shown or returned; stored hashed | no response carries the password |

### Acceptance criteria

| C | Criterion |
|---|---|
| C-1 | A new visitor registers, logs in and lands on Bookings; duplicate email and short password are refused with a clear message |
| C-2 | Anonymous access to any booking screen or operation is refused and leads to login |
| C-3 | A coordinator creates, views, edits, moves through the statuses, cancels and deletes (Lead) a booking; each change shows without reload |
| C-4 | Invalid data is refused with the reason per field, on screen and through the API |
| C-5 | Two Tentative/Confirmed bookings never overlap in the same room; back-to-back works; the refusal names the conflict |
| C-6 | A coordinator sees other coordinators' bookings only as taken slots and cannot read or change them |
| C-7 | Clone → README steps → app runs with demo data, no manual data entry |
| C-8 | Unit tests run green from one command; browser console clean on the demo path |

**Out of scope:** public request form, managing rooms, multiple venues, pricing and payments, buffers
between events, events crossing midnight, recurring events, roles/admin, password reset, email
confirmation, login lockout, notifications, paging, cloud deployment.

## Technologies

| Layer | Choice |
|---|---|
| Backend | .NET 10, ASP.NET Core minimal APIs, OpenAPI + [Scalar](https://scalar.com) |
| Data | PostgreSQL 17, EF Core 10 (Npgsql), snake_case naming, migrations in the repo |
| Auth (delivery 2) | JWT (HS256, 60 min) issued by the Identity API, validated by both APIs |
| Frontend | Angular 21 (LTS line), standalone components, signals, PrimeNG 21 (Aura theme), Font Awesome Free |
| Tests | xUnit v3 on Microsoft Testing Platform, WebApplicationFactory, Testcontainers; Vitest for Angular |
| Runtime | Docker Compose: Postgres, DbSetup, two APIs, nginx serving the Angular build and proxying `/api` |
| CI | GitHub Actions: .NET build + tests, Angular lint + tests + build, Docker images build |

## Architecture

Hexagonal (ports and adapters) with a DDD core. Dependencies point inward, to the Domain.

```mermaid
flowchart LR
    Browser -->|http://localhost:8080| Nginx[nginx + Angular build]
    Nginx -->|/api/identity, /api/users, /api/sessions| IdentityApi[Identity API]
    Nginx -->|/api/bookings, /api/rooms| BookingsApi[Bookings API]
    IdentityApi --> Application
    BookingsApi --> Application
    DbSetup --> Application
    Application --> Domain
    IdentityApi --> Infrastructure
    BookingsApi --> Infrastructure
    IdentityApi --> Database[Infrastructure.Database]
    BookingsApi --> Database
    DbSetup --> Database
    Infrastructure --> Domain
    Database --> Application
    Database --> Postgres[(PostgreSQL)]
```

| Project | Role |
|---|---|
| `VenueBookings.Domain` | Entities, value objects and business rules (booking form, room-day schedule, status flow, visibility), plus the ports its entities call (password hasher, token issuer). No dependencies |
| `VenueBookings.Application` | Use cases: load → domain decides → save, inside a unit of work. Owns the persistence ports (repositories, `IUnitOfWork`). Depends on Domain only |
| `VenueBookings.Infrastructure` | Adapters without a database: password hashing, JWT, venue clock, configuration guards. Depends on Domain |
| `VenueBookings.Infrastructure.Database` | Persistence adapter: its own EF Core model (`…Entity` classes) with a converter to and from the domain, repositories, unit of work, migrations (PostgreSQL). The domain is never mapped by EF. Depends on Application |
| `VenueBookings.Identity.Api` | Composition root: users and sessions endpoints |
| `VenueBookings.Bookings.Api` | Composition root: rooms and bookings endpoints |
| `VenueBookings.DbSetup` | One-shot composition root: applies migrations, seeds the rooms, the demo coordinators and (on an empty store) demo bookings, then exits |

Each project registers its own services in a `DependencyInjection` class (`AddInfrastructure`,
`AddDatabase`, `AddIdentityApi`, `AddBookingsApi`); `Program.cs` only composes them and sets up the
pipeline.

The brief's "Clean Architecture" maps here as Domain = core; Application = use cases; Infrastructure
and the APIs = adapters around it. Details and the reasons behind each choice:
[`harness/architecture.md`](harness/architecture.md) and [`harness/decisions/`](harness/decisions/).

## How to run

### Prerequisites

| Tool | Needed for |
|---|---|
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) | Running the app and the integration tests |
| [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | Running from the IDE and the .NET tests |
| [Node.js 24](https://nodejs.org/) | Running the Angular app outside Docker and its tests |

### With Docker (the whole app)

1. Create the local secrets once. It writes a git-ignored `.env` with a random JWT signing key and
   database password, and sets the same values as .NET user-secrets for running from the IDE:

   ```powershell
   ./setup.ps1
   ```

   On macOS/Linux: `bash setup.sh`.

2. Start everything:

   ```powershell
   docker compose up --build
   ```

3. Open:

   | URL | What |
   |---|---|
   | http://localhost:8080 | The app: log in, or create an account |
   | http://localhost:5101/scalar | Identity API reference (Scalar) |
   | http://localhost:5102/scalar | Bookings API reference (Scalar) |

   The first run seeds the three rooms, two demo coordinators (both with the password `Venue-demo-2026`)
   and ten bookings split between them, in every status, with dates relative to the day you run it:

   | Name | Email |
   |---|---|
   | Ava Collins | `ava@venue.test` |
   | Ben Carter | `ben@venue.test` |

   Log in as Ava, then as Ben, to see how each one sees the other's bookings.

`docker compose down -v` stops everything and drops the database. Postgres listens on `localhost:5432`
(change `POSTGRES_PORT` in `.env` if that port is taken).

### From the IDE

1. Run `./setup.ps1` once and start only the database: `docker compose up -d postgres`.
2. Run `VenueBookings.DbSetup` once, then both APIs. In Visual Studio, open `VenueBookings.slnx` and set
   *Multiple startup projects* (Identity.Api and Bookings.Api). Each API opens its Scalar page:
   Identity on http://localhost:5101, Bookings on http://localhost:5102.
3. Start the Angular dev server, which proxies `/api` to both APIs:

   ```powershell
   cd web; npm install; npm start
   ```

   Then open http://localhost:4200.

Docker and the IDE use the same ports (5101, 5102): run one or the other.

### From an AI client

With an AI coding agent that can run commands in this folder (Claude Code, GitHub Copilot agent mode,
Cursor…), paste this prompt to set up and check the environment:

```text
Set up and run this repository locally, then verify it. Read CLAUDE.md and README.md first.

1. Check the prerequisites and report their versions: Docker (the daemon must be running),
   .NET SDK 10, Node.js 24. If one is missing or Docker is not running, stop and tell me what to install
   or start. Do not install anything yourself.
2. Create the local secrets with ./setup.ps1 on Windows or bash setup.sh on macOS/Linux.
   Never print, copy or commit the values in .env or in the user-secrets.
3. Start the stack with: docker compose up --build -d
4. Wait until db-setup has exited with code 0 and the other containers are running
   (docker compose ps -a). If something fails, show me the relevant lines of docker compose logs.
5. Verify:
   - GET http://localhost:8080/api/identity/health and http://localhost:8080/api/bookings/health
     both return status "Healthy";
   - http://localhost:8080 loads the app;
   - POST http://localhost:8080/api/sessions with {"email":"ava@venue.test","password":"Venue-demo-2026"}
     returns 200 with a token (demo coordinator seeded by db-setup);
   - http://localhost:5101/scalar and http://localhost:5102/scalar open.
Do not change any file in the repository, do not commit and do not push.
Finish with a short report: what ran, what passed, and anything I need to do.
Then ask me whether I want to run the tests. Only if I say yes, run every test with ./test.ps1
(or bash test.sh) and report the totals.
```

## Using the app

| Screen | What the coordinator does |
|---|---|
| **Bookings** (home) | Upcoming bookings by date and time. Own bookings show every detail; rooms other coordinators hold show as **Reserved** (room and time only). Filter by status, room and date range; the filters are kept when you come back. Delete a Lead (with confirmation) |
| **Day view** | One column per room for the chosen day, with free time visible. Click a free spot to start a booking in that room, day and half hour. On a phone, swipe between rooms or use the arrows |
| **Booking form** | Create or edit: event, client, room (with its capacity), date, start and end (15-minute steps), guests, notes. The status buttons offer only the moves allowed now (Hold, Confirm, Complete after it ends, Cancel). Completed and Cancelled bookings are read-only |

Errors come back per field from the API (missing fields, past start, under 30 minutes, over capacity) or as
one message for conflicts, such as "Main Hall is reserved 10:00 AM–2:00 PM." Times show as 12-hour
AM/PM and dates as `Dec, 03 2026`.

## How to test

One command runs every test (.NET unit + integration and Angular):

```powershell
./test.ps1
```

| Command | What |
|---|---|
| `./test.ps1` / `bash test.sh` | Everything. Integration tests need Docker running |
| `./test.ps1 -SkipIntegration` / `bash test.sh --skip-integration` | Everything except tests that need Docker |
| `dotnet test` | .NET tests only |
| `cd web; npm test` | Angular specs (Vitest, watch mode) |
| `cd web; npm run lint` | Angular lint |

Test layers: **unit tests with mocked data** (in-memory fakes and builders) for Domain, Application and the
API endpoints; **integration tests** against a real Postgres in a Testcontainer only where the database is
the point (migrations, repositories, row locks); **Angular specs** with mocked HTTP. See
[`harness/testing.md`](harness/testing.md).

## API documentation

- **Scalar** UI at `/scalar` on each API (Development environment), over the OpenAPI document at
  `/openapi/v1.json`.
- **`.http` files** with an example of every endpoint, runnable from Visual Studio, Rider or VS Code
  (REST Client): [`Identity.Api.http`](src/VenueBookings.Identity.Api/VenueBookings.Identity.Api.http),
  [`Bookings.Api.http`](src/VenueBookings.Bookings.Api/VenueBookings.Bookings.Api.http).

| Endpoint | Auth | Answers | Delivery |
|---|---|---|---|
| `GET /api/identity/health` | anonymous | 200 | 1 |
| `GET /api/bookings/health` | anonymous | 200 | 1 |
| `POST /api/users` — register `{ name, email, password }` | anonymous | 201 session · 400 per field (duplicate email included) | 2 |
| `POST /api/sessions` — log in `{ email, password }` | anonymous | 200 session · 400 "required" · 401 "Invalid email or password." | 2 |
| `GET /api/users/me` | Bearer | 200 user (empty body if the account no longer exists) · 401 | 2 |
| `GET /api/rooms` | anonymous | 200 rooms with capacity | 3 |
| `GET /api/bookings?status=&roomId=&from=&to=` | Bearer | 200 `{ bookings, reservedSlots }` (own bookings in full, others' held rooms as room and time only) · 400 inverted range | 3 |
| `GET /api/bookings/{id}` | Bearer | 200 booking with `nextStatuses` and `canBeDeleted` · 404 missing or someone else's | 3 |
| `POST /api/bookings` | Bearer | 201 Lead · 400 per field | 3 |
| `PUT /api/bookings/{id}` — replace the fields | Bearer | 200 · 400 per field · 404 · 409 clash or read-only | 3 |
| `PUT /api/bookings/{id}/status` — `{ status }` | Bearer | 200 · 404 · 409 refused move, not ended yet or clash | 3 |
| `DELETE /api/bookings/{id}` | Bearer | 204 Lead deleted · 404 · 409 any other status (cancel instead) | 3 |

Every endpoint requires a valid token unless it is marked anonymous (health, register, log in, rooms, and the
OpenAPI/Scalar pages in Development). Malformed input (wrong JSON type, unknown status) answers 400 in every
environment.

A session is `{ token, expiresAt, user: { id, name, email } }`. The token is a JWT (HS256) valid for 60
minutes, never renewed; both APIs validate it with no clock tolerance. The Angular app keeps it in
`localStorage`, sends it as `Authorization: Bearer` to `/api/*` only, and goes back to login when it
expires, when an API answers 401, or on Log out.

## Repository layout

```
src/            .NET projects (Domain, Application, Infrastructure, Infrastructure.Database, two APIs, DbSetup)
tests/unit/         one unit test project per layer (mocked data, no Docker) + TestSupport (shared fakes, builders)
tests/integration/  Integration.Tests (real PostgreSQL in Testcontainers)
web/            Angular 21 app (src/app/core for session/HTTP, src/app/features/<feature> lazy-loaded; one folder per component or service), Dockerfile, nginx.conf
harness/        architecture, conventions, best practices, testing, workflow, glossary, decision records
.github/        CI workflow
CLAUDE.md       entry point for AI coding agents working on this repo
setup.ps1/.sh   local secrets (.env + user-secrets)
test.ps1/.sh    one command for every test
```

## Deliveries

| # | Branch | Scope | Status |
|---|---|---|---|
| 1 | `main` | Architecture, hello page on Docker (removed in delivery 3), README, harness, CLAUDE.md, CI, test scripts | done |
| 2 | `f01-login` | Register, login, JWT, Angular auth (guard, interceptor, Log out), demo coordinators | done |
| 3 | `f02-booking` | Bookings CRUD, statuses, double-booking and capacity rules, list and day view, seed, GenAI section | in review |

Each delivery closes with a pull request to `main`. Workflow: [`harness/workflow.md`](harness/workflow.md).
