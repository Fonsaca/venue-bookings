# Task Management API

RESTful API generated from [`../prompt.md`](../prompt.md): CRUD of tasks owned by existing users.
.NET 10 minimal APIs, EF Core 10 + PostgreSQL 17, xUnit v3, Docker Compose.

## Run

```powershell
Copy-Item .env.example .env   # then set POSTGRES_PASSWORD
docker compose up --build
```

API on http://localhost:5080 (OpenAPI document at `/openapi/v1.json`). Migrations and two seeded users are applied
on start:

| User | Id |
|---|---|
| Alice Smith | `0f8fad5b-d9cb-469f-a165-70867728950e` |
| Bob Jones | `7c9e6679-7425-40de-944b-e07fc1f90ae7` |

## Endpoints

Base route: `/api/users/{userId}/tasks`. A task is only visible through its owner.

| Method | Route | Success | Errors |
|---|---|---|---|
| GET | `/` | 200 list | 404 user not found |
| GET | `/{taskId}` | 200 task | 404 task not found |
| POST | `/` | 201 + `Location` | 400 validation · 404 user not found |
| PUT | `/{taskId}` | 200 task | 400 validation · 404 task not found |
| DELETE | `/{taskId}` | 204 | 404 task not found |

Body (snake_case JSON): `title` (required, ≤ 200), `description` (required, ≤ 2000), `status` (required:
`Pending`, `InProgress`, `Done`), `due_date` (optional, `yyyy-MM-dd`). Errors are RFC 9457 problem details; 400
lists every invalid field at once.

```powershell
curl -X POST http://localhost:5080/api/users/0f8fad5b-d9cb-469f-a165-70867728950e/tasks `
  -H "Content-Type: application/json" `
  -d '{"title":"Write report","description":"Quarterly report","status":"Pending","due_date":"2026-12-31"}'
```

## Architecture

Dependencies point inwards: Api → Infrastructure → Repository → Application → Domain.

| Project | Responsibility |
|---|---|
| `TaskManagement.Domain` | `TaskItem` aggregate (all task rules) |
| `TaskManagement.Application` | `ITaskService` use cases, repository interfaces, request/response models, `Result<T>` (success, not found, invalid) |
| `TaskManagement.Repository` | Database entities (`TaskEntity`, `UserEntity`), entity ↔ domain mapping, repositories on `DbContext` |
| `TaskManagement.Infrastructure` | `TaskManagementDbContext`, table mappings, migrations, user seed, PostgreSQL setup |
| `TaskManagement.Api` | Minimal API endpoints, `Result<T>` → HTTP mapping, composition root |

Each layer registers its own services (`AddApplication`, `AddInfrastructure`, `AddRepositories`); `Program.cs` only
composes. Task rules are validated once, in the aggregate.

## Tests

```powershell
dotnet test --solution TaskManagement.slnx
```

| Project | Covers |
|---|---|
| `TaskManagement.Domain.Tests` | Task creation and update rules |
| `TaskManagement.Application.Tests` | Use cases with in-memory fakes and a fake clock |
| `TaskManagement.Repository.Tests` | Entity ↔ domain mapping |
| `TaskManagement.Api.Tests` | HTTP status codes and JSON contract through `WebApplicationFactory`, no database |

## Out of scope

Not requested by the prompt: authentication (`userId` comes from the route), pagination and filtering, optimistic
concurrency, status transition rules and user management.

## New migration

```powershell
dotnet tool restore
dotnet ef migrations add <Name> --project src/TaskManagement.Infrastructure --startup-project src/TaskManagement.Infrastructure --output-dir Persistence/Migrations
```
