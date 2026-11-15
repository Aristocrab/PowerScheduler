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
| `Region` | `GridSector`, `ConsumerQueue`; optional `CapacityMw` (schedules are generated only for regions that have it) |
| `Schedule` | `ScheduleSlot` (one per region and day; created and rebuilt only by the generator; finished slots never change, a slot in progress is shortened to the moment of a rebuild) |
| `Factor` | `FactorWeight` (current weight, enabled flag) |
| `Plugin` | the factors and solvers it provides (by key) |
| `ScheduleCalculationJob` | one generator run for one region: status, result, warnings, error |
| `SchedulerSettings` | the single settings row: daily generation time, active solver key, AI base URL and encrypted API key |
| `User` | `RefreshToken` |

Aggregates reference each other by `Guid` id only, never by navigation across aggregate boundaries.

### v2: generated schedules

- Schedules are never created or edited by hand; the one allowed action is `POST /api/Schedules/generate` (moderator or admin), which makes the same `RequestAsync` call as the daily run. A hosted worker (`DailyGenerationWorker`) and change triggers (capacity, factor weight/switch, plugin on/off, active algorithm) ask `IScheduleGenerationService` to queue one `ScheduleCalculationJob` per region that has a capacity; `CalculationWorker` runs them.
- A run plans from the current minute to the end of the horizon (Europe/Kyiv): the slot in progress is planned as a whole and then cut at "now" (its past part stays, a running outage is shortened), slots beyond the horizon lose their outages that have not started. Deficit = total queue load − region capacity goes to the solver as `SchedulingProblem.RequiredOutageLoadMw`; there are no schedule constraints, the algorithm decides. Horizon (1-7 days, default 2), slot length (15/30/60 min, default 60), automatic generation (on/off) and whether critical consumers may be cut as a last resort (`SchedulingProblem.AllowCriticalCuts`) live in `SchedulerSettings` and are edited by admins; there is no `Scheduling` configuration section any more. A change of any of them rebuilds (via `IScheduleGenerationService.RequestAutomaticAsync`, which does nothing while automatic generation is off); the manual Generate action always works.
- Every built-in factor and solver is its own built-in `Plugin` row (`IsBuiltIn`, seeded at startup from `BuiltInPluginCatalog`); switching it off takes effect at once. The active algorithm lives in `SchedulerSettings`; if it is unavailable the run fails visibly and existing schedules stay.
- Public holidays are a hardcoded built-in factor (`UkrainianHolidays`); there is no holiday entity or API.
- Regions are a fixed set of 27 (24 oblasts, Crimea, Kyiv and Sevastopol cities, `DefaultRegionCatalog`), created at startup by code and never added, changed or deleted through the API; sectors and queues stay admin-editable. Every region starts with `DefaultCapacityMw` (1000 MW, so no deficit); startup gives it to regions that have none. With `Seed:DemoData` (on in `appsettings.Development.json`) every region without queues also gets demo sectors, 3-6 queues and a capacity at startup (`DemoDataCatalog`, deterministic per region code); regions that already have queues are left alone.
- Every name a plugin exposes exists in Ukrainian and English: factors and solvers implement `DisplayNames` (`uk` and `en`, required, replaces the old `DisplayName`), and the assembly carries `[assembly: PluginDisplayName("укр", "eng")]`. A plugin that lacks any of them is not loaded and its card shows why. The API returns `name: { uk, en }` and the UI picks by locale; keys stay as identifiers.
- `GET /api/Plugins` is readable by moderators and admins, plugin management by admins only; capacity, algorithms and settings (read) are moderator-level, settings (write) is admin-only.

### v2.4: AI chat

- A floating chat button (bottom right, `ChatWidget`) opens a panel; the button exists only when `SchedulerSettings.AiConfigured` (URL, key and model all set; `GET /api/Chat/status`, anonymous). Admins edit the AI connection (URL, model, key) with `PUT /api/Settings/ai`; moderators and admins edit generation settings with `PUT /api/Settings/generation`.
- `POST /api/Chat/stream` is open to everyone and streams server-sent events (`ChatStreamEvent`: `Text` = whole text so far, `Approvals`, `Done`, `Error` with a code). Rate limit: 10 messages/min per IP for anonymous, 30/min per user. The server keeps no conversation: the browser sends the last 20 messages each time.
- `ChatService` uses `Microsoft.Extensions.AI` (OpenAI-compatible client from `IChatClientFactory`, `FunctionInvokingChatClient`, at most 5 tool calls in a row, 800 output tokens) and asks for the JSON schema of `ChatReply` (`text`, `followUps`).
- Tools are chosen by the caller's role on the server (`ChatToolCatalog`, `ChatToolsFactory`): everyone gets public outage reads; moderators and admins also read capacity/factors/algorithms/plugins/calculations/settings and change capacity, factor weight, active algorithm, generation, generation settings; admins also switch plugins and edit sectors and queues. Every change is an `ApprovalRequiredAIFunction` (the user confirms a card first; the approval round-trips through the browser) and is logged by Serilog. The AI connection and user accounts can never be changed through the chat. Tool requests go through the same FluentValidation validators as the controllers.

### Building blocks
- Abstract `Entity` class (`Entities/Shared/Entity.cs`): `Id`, `CreatedAt`, `UpdatedAt`. Timestamp setters are `internal` (visible to Application through `InternalsVisibleTo`) and set only by `AppDbContext`.
- Aggregate roots are `sealed` classes with private setters, a private constructor for EF, and a static factory (`Create(...)`) that enforces invariants. State changes go through methods named after intent (`Publish()`, `AddSlot(...)`, `ChangeWeight(...)`), not property setters.
- Value objects are sealed classes inheriting `ValueObject` (equality by components). No `record`.
- Invariant violations throw `DomainException` (mapped to `400`/`409` by the API); expected outcomes (not found, has dependents) are result enums.


### v2.5: plugins written in the chat

- An admin can describe a factor or an algorithm in the chat and the AI writes it as C# source; the system compiles it with Roslyn (`Features/PluginAuthoring`: `PluginCompiler`, `PluginSourceAnalyzer`, `PluginSmokeTest`, `PluginAuthoringService`) and stores it as a normal plugin DLL named `ai-<key>.dll`, **switched off**. Admin-only tools: `get_plugin_authoring_guide`, `check_plugin_code` (compile + analyse, runs nothing) and `create_plugin` (a confirmation card shows the whole code).
- The analyzer allows only System (without Type, Activator, Environment, GC, Console, threads, Task.Run), System.Collections.Generic, System.Linq, System.Globalization, System.Text, System.Threading.Tasks, NodaTime and the plugin contract; typeof, GetType, extern/native code and assembly attributes are rejected. It is a filter, NOT a sandbox: the admin reading the code is the real protection, and an enabled plugin runs in the server process.
- The code RUNS only after the admin confirmed it (`PluginSmokeTest`: contract and key checks, then one run on a made-up problem under a 3 s timeout). Limits: 200 lines, 20 KB. The SHA-256 of the source is logged.
- `IPluginRegistry` is now a growing registry (not DI registrations): plugin factors and solvers are read from it (`Factors`, `Solvers`, `Register`), so a new plugin, uploaded or written in the chat, needs no restart. Built-in components stay in DI.
- What a factor gets in `FactorContext` besides the slots: `Logger` (a Microsoft.Extensions.Logging `ILogger`, category `Plugin.<key>`, goes to Serilog) and `Http` (an `HttpClient` from `IHttpClientFactory`, named client `PluginHttp.ClientName`: public addresses only, the address is checked at connect time so loopback, private, link-local and cloud-metadata addresses and redirects to them are refused; 10 s per request, 1 MB per response). Both are optional with safe defaults (null logger, a client that refuses everything), so older plugins keep working. There is NO `HttpContext`: runs happen in a background worker. Chat-written factors may use `context.Logger`, `context.Http`, System.Text.Json and the HTTP request/response types, but never create their own `HttpClient`; the creation test run really calls the web service (12 s limit).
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
- Read endpoints are anonymous, except plugins, capacity and settings (moderator-level reads). Write endpoints use `[Authorize(Roles = ...)]`. Moderator-level endpoints (schedules, calculations, factors and weights) allow both roles: `[Authorize(Roles = nameof(UserRole.Moderator) + "," + nameof(UserRole.Admin))]`. Admin-only endpoints (users, plugins, regions) use `[Authorize(Roles = nameof(UserRole.Admin))]`.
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
  - `IScheduleSolver` — unique key; takes a `SchedulingProblem` (queues, required outage load, weighted factor scores) and returns a `SchedulingSolution`.
- Built-in factors (weather, public holidays, day type, night hours) and built-in solvers implement the same interfaces and are registered the same way as plugins.
- Factor weights are stored per factor in the database (`FactorWeight`) and edited by moderators/admins. A newly discovered factor gets a default weight.
- The generator applies weights to factor scores, then runs the active solver.
- Generation is asynchronous: the system creates a `ScheduleCalculationJob`; a queue and a hosted worker run it; the history is read by polling.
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
8. **Factors** — `Factor` + `FactorWeight`, built-in factors (weather via port, public holidays, day type, night hours), weights API.
9. **Schedules** — `Schedule` aggregate with slots (v2: generated and read-only).
10. **Solvers and calculation** — built-in solvers, keyed registration, `ScheduleCalculationJob`, queue + worker, calculation API.
11. **Plugins** — folder scan on startup, `AssemblyLoadContext` loading, keyed registration, `Plugin` aggregate, admin listing/enable endpoints.
12. **Read models and extras** — map/overview endpoints, final pass on docs and tests.
