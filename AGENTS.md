# PowerScheduler

## 0. Project

**PowerScheduler** is a system for adaptive rescheduling of power supply outage schedules (графіки електропостачання).

- **Result**: an outage schedule for a region (oblast).
- **Approach**: schedules are built from *factors* and *algorithms* based on scheduling theory.
- **Factors** (weather, public holidays, day type, night hours, ...) describe the conditions the schedule adapts to. Each factor has a weight.
- **Algorithms** (solvers) use the weighted factors and scheduling-theory methods to produce the schedule.
- **Extensibility**: factors and algorithms implement their own interfaces. DLL plugins add new factors and/or algorithms without changing the core.
- **Built-in factors** live in the code but are written exactly like plugins, behind the same interface.
- **Access**: anonymous users have read-only access. Moderators manage schedules and factors. Admins can do everything a moderator can, plus manage users, plugins and regions. No public registration: the first admin is seeded on startup, admins create moderators.

Architecture: Domain-Driven Design with feature slices. English code; Ukrainian terms are mapped below.

### Glossary (Ukrainian → code)

| Ukrainian | Code |
| :--- | :--- |
| графік (електропостачання) | `Schedule` |
| відключення / слот | `ScheduleSlot` |
| обмеження | `ScheduleConstraint` |
| область | `Region` |
| сектор мережі | `GridSector` |
| черга споживачів | `ConsumerQueue` |
| чинник | `Factor` / `IScheduleFactor` |
| вага чинника | `FactorWeight` |
| алгоритм | `Solver` / `IScheduleSolver` |
| розрахунок | `ScheduleCalculationJob` |
| мод / плагін | `Plugin` |
| свято | `PublicHoliday` |

## 1. Stack

| Concern       | Technology                                                               |
| :------------ | :----------------------------------------------------------------------- |
| Runtime       | .NET 10, nullable enabled, `.slnx` solution                              |
| Orchestration | .NET Aspire                                                              |
| Web           | ASP.NET Core Web API, controllers only                                   |
| Database      | PostgreSQL (`powerschedulerdb`)                                          |
| ORM           | Entity Framework Core + `Npgsql.EntityFrameworkCore.PostgreSQL.NodaTime` |
| Date/time     | NodaTime                                                                 |
| Validation    | FluentValidation                                                         |
| Mapping       | Mapster                                                                  |
| DI scanning   | Scrutor                                                                  |
| Logging       | Serilog                                                                  |
| Auth          | JWT (roles: Moderator, Admin; anonymous read-only)                       |
| API docs      | OpenApi + Scalar                                                         |
| Observability | OpenTelemetry                                                            |
| Containers    | Docker                                                                   |
| Tests         | xUnit v3, Shouldly, NetArchTest.Rules                                    |

## 2. Solution Layout

Project names are prefixed `PowerScheduler.`

| Project | Role | References |
| :--- | :--- | :--- |
| `Domain` | `Entities/` (aggregates, entities, value objects; abstract `Entity` in `Entities/Shared/`) and `Enums/`. Only NodaTime as a dependency | nothing |
| `Application` | Feature slices (use-case services, validators, DTOs) and `Database/` (`AppDbContext`, configurations, migrations). No separate Persistence project | Domain, PluginContract |
| `WebApi` | Controllers, filters, model binding, `Program.cs` | Application, ServiceDefaults |
| `PluginContract` | `IScheduleFactor`, `IScheduleSolver` and plain DTOs shared with plugins | nothing |
| `ServiceDefaults` | Aspire shared defaults (telemetry, health, resilience) | — |
| `AppHost` | Aspire orchestration: Postgres, WebApi, Scalar | — |
| `Tests` | Unit and architecture tests | all |

Enforced by architecture tests: Domain depends on nothing in the solution; Application does not reference WebApi; PluginContract references no project; entities and aggregate roots are `sealed`.

Each assembly has an `*AssemblyMarker` class used for scanning.

## 3. Domain (DDD)

Domain has no per-aggregate folders:

- `Domain/Entities/` — all aggregates and entities, one file each.
- `Domain/Entities/Shared/` — shared building blocks: abstract `Entity`, `ValueObject`.
- `Domain/Enums/` — all enums.

### Aggregates
| Aggregate root | Owns |
| :--- | :--- |
| `Region` | `GridSector`, `ConsumerQueue` |
| `Schedule` | `ScheduleSlot`, `ScheduleConstraint` |
| `Factor` | `FactorWeight` (current weight, enabled flag) |
| `Plugin` | the factors and solvers it provides (by key) |
| `ScheduleCalculationJob` | status, result reference |
| `PublicHoliday` | — |
| `User` | `RefreshToken` |

Aggregates reference each other by `Guid` id only, never by navigation across aggregate boundaries.

### Building blocks
- Abstract `Entity` class (`Entities/Shared/Entity.cs`): `Id`, `CreatedAt`, `UpdatedAt`. Timestamp setters are `internal` (visible to Application through `InternalsVisibleTo`) and set only by `AppDbContext`.
- Aggregate roots are `sealed` classes with private setters, a private constructor for EF, and a static factory (`Create(...)`) that enforces invariants. State changes go through methods named after intent (`Publish()`, `AddSlot(...)`, `ChangeWeight(...)`), not property setters.
- Value objects are sealed classes inheriting `ValueObject` (equality by components). No `record`.
- Invariant violations throw `DomainException` (mapped to `400`/`409` by the API); expected outcomes (not found, has dependents) are result enums.

## 4. Application: Feature Slices

`Application/Features/<FeatureName>/` with subfolders:

- `Dtos/` — `<Action><Entity>Request` / `<Entity>Response`
- `Interfaces/` — ports for external systems (weather provider, plugin file access)
- `Services/` — use-case service: `I<Feature>Service` + `<Feature>Service`
- `Validators/` — `<RequestName>Validator`

Cross-feature shared types (`PagedResult<T>`, result enums, exceptions) live in `Application/Common/`.

Services load an aggregate through `AppDbContext`, call its methods, then `SaveChangesAsync`. No repositories, no unit-of-work abstraction.

## 5. Conventions

### Naming
- Entities and value objects: singular nouns. Services and controllers: plural feature name + `Service` / `Controller`.
- Interfaces `I`-prefixed; service implementations sit next to their interface.
- Private fields `_camelCase`.
- EF configurations: `<Entity>Configuration : IEntityTypeConfiguration<T>` in `Database/Configurations/`.
- Factor and solver keys are lowercase kebab-case strings (`weather`, `round-robin-fairness`), unique.

### C\#
- Explicit constructors with `private readonly` fields. DTOs are classes with `required` + `init` properties.
- Collection expressions `[...]`.
- Nullable reference types; production code uses `!` only in EF's `= null!;` initializers.
- Every async method takes `CancellationToken` last, ends with `Async`, and passes the token on.
- Enforced mechanically, so a red build or test names the violation: file-scoped namespaces (`.editorconfig`), nullable warnings as errors and `DateTime`/`DateTimeOffset` banned (`Directory.Build.props`, `BannedSymbols.txt`), no `record`s, primary constructors or stray `!` (`SourceRulesTests`), `Async` naming and token position (`AsyncConventionTests`).

### NodaTime
- Use `Instant`, `LocalDate`, `LocalTime`, `Duration`, `Interval`, `ZonedDateTime`; inject `IClock` for "now".
- JSON and model binding are configured for NodaTime (`DateTimeZoneProviders.Tzdb`).

## 6. API Rules

- Controllers only (`[ApiController]`, `ControllerBase`, `[Route("api/[controller]")]`). No Minimal APIs, no CORS.
- Controllers accept `Request` DTOs and return `Response` DTOs, never domain objects; no mapping and no business logic in controllers.
- Read endpoints are anonymous. Write endpoints use `[Authorize(Roles = ...)]`. Moderator-level endpoints (schedules, calculations, factors and weights) allow both roles: `[Authorize(Roles = nameof(UserRole.Moderator) + "," + nameof(UserRole.Admin))]`. Admin-only endpoints (users, plugins, regions) use `[Authorize(Roles = nameof(UserRole.Admin))]`.
- No public register endpoint; admins create moderators. Login and refresh only.
- List endpoints are paginated (`page`, `pageSize`) and return `PagedResult<T>`; services clamp `page >= 1`, `pageSize` 1..100.
- Delete returns a result enum that the controller maps to status codes.
- Validation runs through `FluentValidationActionFilter`; validators live in the slice and may inject `AppDbContext`.

## 7. Data Access

- Services inject `AppDbContext` and query with LINQ directly.
- Call `SaveChangesAsync` once per logical operation.
- Entity → response: Mapster `.Adapt<T>()` inside services; request → aggregate through the aggregate's factory method.
- Mapping via `IEntityTypeConfiguration<T>`, not data annotations; value objects mapped as owned types.
- Migrations in `Application/Database/Migrations`, applied on startup.

## 8. Factors, Solvers, Plugins

- `PluginContract` defines:
  - `IScheduleFactor` — unique key; evaluates a `FactorContext` (region, period, slots) into a normalized score per slot.
  - `IScheduleSolver` — unique key; takes a `SchedulingProblem` (queues, constraints, weighted factor scores) and returns a `SchedulingSolution`.
- Built-in factors (weather, public holidays, day type, night hours) and built-in solvers implement the same interfaces and are registered the same way as plugins.
- Factor weights are stored per factor in the database (`FactorWeight`) and edited by moderators/admins. A newly discovered factor gets a default weight.
- The calculation service applies weights to factor scores, then runs the chosen solver.
- Calculations are asynchronous: a request creates a `ScheduleCalculationJob`; a queue and a hosted worker run it; status is read by polling.
- Plugins are DLLs placed in a plugins folder and scanned on startup. Each DLL loads in its own `AssemblyLoadContext`; types implementing `IScheduleFactor` / `IScheduleSolver` are registered by key.
- External data (weather) is accessed through a port in `Interfaces/`, implemented with a typed `HttpClient`.

## 9. Dependency Injection

- `Program.cs` registers infrastructure explicitly (DbContext, JWT, clock, HTTP clients, hosted worker).
- Classes ending in `Service` in Application are registered by Scrutor as scoped, as implemented interfaces.
- Factors and solvers are registered as keyed services by their key.

## 10. Tests

- xUnit v3 + Shouldly.
- Domain tests: aggregate invariants, no database.
- Architecture tests (NetArchTest): layer dependencies, `PluginContract` isolation, sealed entities.

## 11. Workflow

- Run the app via the `aspire` CLI (`aspire start`, `aspire wait`, `aspire describe`, `aspire logs`); never `dotnet run` on AppHost.
- Inspect the full log before fixing build/runtime errors; do not guess.
- After code changes run `dotnet build` and `dotnet test`.
- Do not remove or alter existing comments, docstrings or license headers.

## 12. Plan: Development from Scratch

Each step ends with green `dotnet build` and `dotnet test`.

1. **Skeleton** — solution, projects and references from section 2, `*AssemblyMarker`s, ServiceDefaults, AppHost (Postgres + WebApi + Scalar), architecture tests.
2. **Domain core** — `Entity`, `ValueObject`, `DomainException`, enums; `Region` aggregate with `GridSector` and `ConsumerQueue`.
3. **Database** — `AppDbContext`, NodaTime/Npgsql, configurations, timestamps, first migration, migrate on startup.
4. **API foundation** — `Program.cs`, Serilog, FluentValidation filter, NodaTime binding/JSON, `PagedResult<T>`, result enums, error handling.
5. **Auth** — `User`, `RefreshToken`, password hashing, JWT, login/refresh, seeded admin, admins create moderators, roles on endpoints.
6. **Regions and queues** — CRUD slices with pagination and validators.
7. **PluginContract** — `IScheduleFactor`, `IScheduleSolver`, problem/solution DTOs.
8. **Factors** — `Factor` + `FactorWeight`, built-in factors (weather via port, public holidays, day type, night hours), weights API, `PublicHoliday` slice.
9. **Schedules** — `Schedule` aggregate with slots and constraints, constraint checking, lifecycle (draft → published).
10. **Solvers and calculation** — built-in solvers, keyed registration, `ScheduleCalculationJob`, queue + worker, calculation API.
11. **Plugins** — folder scan on startup, `AssemblyLoadContext` loading, keyed registration, `Plugin` aggregate, admin listing/enable endpoints.
12. **Read models and extras** — map/overview endpoints, final pass on docs and tests.
