# PowerScheduler

Adaptive planning of **power outage schedules** (графіки відключень електропостачання) for the regions of Ukraine.

The system looks at how much power a region has, how much its consumer queues need, and what the day looks
like (weather, holidays, weekend, night), and it **generates** the outage schedule by itself, again and again,
as conditions change. Nobody draws schedules by hand.

- [Features](#features)
- [How it works](#how-it-works)
- [Architecture](#architecture)
- [Tech stack](#tech-stack)
- [Getting started](#getting-started)
- [Configuration](#configuration)
- [Domain model](#domain-model)
- [Schedule generation](#schedule-generation)
- [Factors and solvers](#factors-and-solvers)
- [Plugins](#plugins)
- [AI assistant](#ai-assistant)
- [REST API](#rest-api)
- [Web console](#web-console)
- [Code conventions](#code-conventions)
- [Testing](#testing)
- [Project layout](#project-layout)

## Features

**Scheduling**

- Schedules are **generated automatically**: once a day, at startup, and whenever something that affects them
  changes (capacity, factor weights, plugins on or off, the active algorithm). A moderator can also press
  *Generate* on demand. Schedules cannot be created or edited by hand.
- One schedule per region and day, split into slots of 15, 30 or 60 minutes, for a horizon of 1 to 7 days.
- The planner works from the *current minute*: finished slots never change, the slot in progress is cut at
  "now", and everything that has not started is replanned.
- Every run is recorded as a calculation job with status, warnings and errors.

**Pluggable logic**

- **Factors** describe conditions (weather, public holidays, day type, night hours). Each has an editable weight.
- **Solvers** (algorithms) turn weighted factors and queues into outage assignments. Two are built in.
- New factors and solvers ship as **DLL plugins**, uploaded in the UI with no restart. Built-in ones are
  written exactly like plugins and can be switched off the same way.
- Admins can even **describe a plugin in the chat** (a factor, an algorithm, a widget or several together); the AI
  writes C#, the server compiles and checks it, and stores it switched off for review. The empty chat offers
  ready-made example requests.

**Regions and consumers**

- 27 fixed regions (24 oblasts, Crimea, the cities of Kyiv and Sevastopol), created at startup.
- Each region has grid sectors, consumer queues (with a priority and a load in MW) and a power capacity.
- Critical consumers are never cut unless the operator allows it as a last resort.
- Development demo data: sectors, queues and capacity for every region.

**Web console** (React, Ukrainian and English)

- Public map of Ukraine showing who is without power now and next, with a per-region drawer.
- Management pages for schedules, calculations, factors, algorithms, capacity, regions, plugins, users, settings.
- Floating AI chat with streaming answers and confirmation cards for any change it proposes.

**Security and operations**

- JWT access tokens plus rotating refresh tokens; roles *Moderator* and *Admin*; anonymous read-only access.
- No public registration. The first admin is seeded; admins create moderators.
- The AI API key is encrypted at rest (ASP.NET Data Protection).
- Rate limiting on the chat, response compression, OpenTelemetry, Serilog, health endpoints.

## How it works

```mermaid
flowchart LR
    T[Daily timer / startup / change triggers / Generate button] --> G[ScheduleGenerationService]
    G -->|one job per region with capacity| Q[(Calculation queue)]
    Q --> W[CalculationWorker]
    W --> F[Evaluate enabled factors]
    F --> P[Build SchedulingProblem]
    P --> S[Active solver]
    S --> R[Merge outages, write slots, record warnings]
    R --> DB[(PostgreSQL)]
    DB --> API[REST API] --> UI[Web console / map / chat]
```

1. A trigger asks the generation service for a run. It queues one `ScheduleCalculationJob` per region that
   has a capacity.
2. A hosted worker takes the jobs one at a time.
3. Every enabled factor with a weight above zero scores each slot (how well an outage is *tolerated*, 0 to 1).
4. The worker builds a `SchedulingProblem`: queues, slots, weighted scores and the **required outage load**
   (total queue load minus region capacity).
5. The active solver returns the outage assignments (queue and slot).
6. Adjacent slots of one queue are merged into one outage, the schedule is written and warnings are stored.

## Architecture

Domain-Driven Design with **feature slices**. English code; Ukrainian domain terms are mapped in the
[glossary](#glossary).

```mermaid
flowchart TB
    AppHost[AppHost<br/>Aspire orchestration] --> WebApi
    AppHost --> Web[Web<br/>React SPA]
    AppHost --> PG[(PostgreSQL)]
    Web -->|/api proxy| WebApi[WebApi<br/>controllers, auth, workers]
    WebApi --> Application[Application<br/>feature slices, AppDbContext]
    WebApi --> ServiceDefaults
    Application --> Domain[Domain<br/>aggregates, enums]
    Application --> PluginContract[PluginContract<br/>IScheduleFactor, IScheduleSolver]
    Plugins[Plugin DLLs] -.->|implement| PluginContract
```

| Project | Role | References |
| :--- | :--- | :--- |
| `PowerScheduler.Domain` | Aggregates, entities, value objects, enums. Only NodaTime as a dependency | nothing |
| `PowerScheduler.Application` | Feature slices (services, validators, DTOs) and `Database/` (`AppDbContext`, configurations, migrations) | Domain, PluginContract |
| `PowerScheduler.WebApi` | Controllers, filters, JWT, hosted workers, `Program.cs` | Application, ServiceDefaults |
| `PowerScheduler.PluginContract` | The interfaces and plain DTOs shared with plugins | nothing |
| `PowerScheduler.ServiceDefaults` | Aspire shared defaults: telemetry, health, resilience | n/a |
| `PowerScheduler.AppHost` | Aspire orchestration: Postgres, WebApi, frontend | n/a |
| `PowerScheduler.Web` | React operations console | n/a |
| `PowerScheduler.Tests` | Unit, feature and architecture tests | all .NET projects |

Architecture tests enforce the dependency rules: Domain depends on nothing in the solution, Application does
not reference WebApi, PluginContract references no project, and entities are `sealed`.

### Feature slices

Each feature lives in `Application/Features/<Feature>/`:

```
Features/Schedules/
├── Dtos/         <Action><Entity>Request, <Entity>Response
├── Interfaces/   ports to external systems
├── Services/     ISchedulesService + SchedulesService (the use cases)
└── Validators/   <RequestName>Validator (FluentValidation)
```

Features: Algorithms, Auth, Calculations, Capacity, Chat, ConsumerQueues, Factors, Generation, GridSectors,
Overview, PluginAuthoring, Plugins, Regions, Schedules, Settings, Users.

There are no repositories and no unit-of-work layer. A service loads an aggregate through `AppDbContext`,
calls a method on it, and calls `SaveChangesAsync` once.

### Request flow

```mermaid
sequenceDiagram
    participant C as Client
    participant K as Controller
    participant V as FluentValidationActionFilter
    participant S as Service
    participant D as AppDbContext
    C->>K: HTTP request (Request DTO)
    K->>V: validate
    V-->>C: 400 problem details if invalid
    K->>S: call use case
    S->>D: load aggregate, call domain method
    S->>D: SaveChangesAsync
    S-->>K: Response DTO / result enum
    K-->>C: 200 / 404 / 409 ...
```

Controllers contain no business logic and no mapping. Domain rule violations throw `DomainException`, which
`GlobalExceptionHandler` maps to `400` or `409`. Expected outcomes (not found, has dependents) are result enums.

### Background work

| Component | Purpose |
| :--- | :--- |
| `DailyGenerationWorker` | Starts a generation at the configured daily time and at startup |
| `CalculationWorker` | Reads the in-memory channel queue (`ChannelCalculationQueue`) and runs one job at a time |

Jobs interrupted by a restart are marked `Failed`; jobs still pending are queued again on startup.

## Tech stack

| Concern | Technology |
| :--- | :--- |
| Runtime | .NET 10, nullable enabled, `.slnx` solution |
| Orchestration | .NET Aspire |
| Web | ASP.NET Core Web API (controllers only) |
| Database | PostgreSQL, EF Core + `Npgsql.EntityFrameworkCore.PostgreSQL.NodaTime` |
| Date and time | NodaTime |
| Validation / mapping / DI scanning | FluentValidation, Mapster, Scrutor |
| Logging / telemetry | Serilog, OpenTelemetry |
| Auth | JWT bearer (roles `Moderator`, `Admin`) |
| API docs | OpenAPI + Scalar |
| AI | `Microsoft.Extensions.AI` with an OpenAI-compatible endpoint |
| Plugin compilation | Roslyn (`Microsoft.CodeAnalysis.CSharp`) |
| Weather | Open-Meteo |
| Frontend | React 19, Vite, TypeScript, Mantine, TanStack Query, Zustand, react-router, i18next, Recharts, d3-geo |
| Tests | xUnit v3, Shouldly, NetArchTest.Rules |

## Getting started

### Prerequisites

- .NET 10 SDK
- Docker (for PostgreSQL, started by Aspire)
- Node.js and pnpm (for the frontend)
- The [Aspire CLI](https://aspire.dev)

### Run everything

Start the stack with the Aspire CLI (Postgres, WebApi and the frontend). Do not `dotnet run` the AppHost.

```bash
aspire start          # builds and starts everything
aspire wait webapi    # waits until the API is healthy
aspire describe       # shows resources and URLs (frontend, Scalar)
aspire logs webapi    # follow API logs
aspire stop
```

| What | Where |
| :--- | :--- |
| Frontend | `http://localhost:5173` (fixed port, so a tunnel can point at it) |
| API reference (Scalar) | `/scalar` on the WebApi HTTPS endpoint, Development only |

In Development:

- Migrations are applied on startup.
- The admin `admin` / `Admin12345!` is seeded.
- The 27 regions are created and demo sectors, queues and capacities are added (`Seed:DemoData`), so the map
  has outages to show right away.
- The database lives in the Docker volume `powerscheduler-postgres-data`. To start from scratch, stop the app
  and run `docker volume rm powerscheduler-postgres-data`.

### Build and test

```bash
dotnet build
dotnet test

cd PowerScheduler.Web
pnpm install
pnpm typecheck && pnpm lint && pnpm build
```

### Production setup

Outside Development nothing is seeded for you:

1. Set `Jwt:SigningKey` to a long random secret.
2. Set `SeedAdmin:Username` and `SeedAdmin:Password` for the first admin.
3. Every region starts at 1000 MW without queues. An admin adds sectors and queues, then a moderator or admin
   sets each region's real capacity on the Capacity page.
4. Optionally set the AI connection in Settings (admin).

## Configuration

| Setting | Default | Meaning |
| :--- | :--- | :--- |
| `ConnectionStrings:powerschedulerdb` | provided by Aspire | PostgreSQL connection |
| `Jwt:SigningKey` | none (dev key in Development) | Secret for signing JWTs |
| `Jwt:AccessTokenMinutes` | `15` | Access token lifetime |
| `Auth:RefreshTokenDays` | `14` | Refresh token lifetime |
| `SeedAdmin:Username` / `SeedAdmin:Password` | none | First admin, created if missing |
| `Seed:DemoData` | `false` (`true` in Development) | Demo sectors, queues and capacity for empty regions |
| `Plugins:Folder` | `plugins` | Folder scanned for plugin DLLs, relative to the content root |
| `Plugins:MaxUploadBytes` | 20 MB | Upload size limit |
| `DataProtection:KeysFolder` | `keys` | Where Data Protection keys are kept (encrypts the AI key) |
| `Weather:BaseUrl`, `Weather:Locations` | Open-Meteo, Kyiv | Weather provider and coordinates |

Runtime settings (stored in the database, edited in the UI):

| Setting | Default | Who edits |
| :--- | :--- | :--- |
| Daily generation time | 00:05 | moderator, admin |
| Horizon | 2 days (1 to 7) | moderator, admin |
| Slot length | 60 min (15, 30 or 60) | moderator, admin |
| Automatic generation | on | moderator, admin |
| Allow cutting critical consumers as a last resort | on | moderator, admin |
| Active algorithm | `round-robin-fairness` | moderator, admin |
| AI base URL, model, API key | empty (chat disabled) | admin |

## Domain model

```mermaid
erDiagram
    Region ||--o{ GridSector : has
    Region ||--o{ ConsumerQueue : has
    GridSector ||--o{ ConsumerQueue : groups
    Region ||--o{ Schedule : "one per day"
    Schedule ||--o{ ScheduleSlot : contains
    Region ||--o{ ScheduleCalculationJob : "runs for"
    Factor ||--|| FactorWeight : "current weight"
    Plugin }o--o{ Factor : provides
    User ||--o{ RefreshToken : owns
```

| Aggregate root | Owns / meaning |
| :--- | :--- |
| `Region` | `GridSector`, `ConsumerQueue`, optional `CapacityMw` (schedules are generated only for regions with one) |
| `Schedule` | `ScheduleSlot`s: one schedule per region and day, written only by the generator |
| `Factor` | `FactorWeight`: current weight and enabled flag |
| `Plugin` | The factors and solvers it provides, by key; built-ins are plugins too |
| `ScheduleCalculationJob` | One generator run for one region: status, result, warnings, error |
| `SchedulerSettings` | The single settings row: schedule, solver, AI connection |
| `PluginSettingValue` | One value of a plugin setting (secrets encrypted) |
| `User` | `RefreshToken`s |

Enums: `ConsumerPriority` (Low, Normal, High, Critical), `CalculationStatus` (Pending, Running, Succeeded,
Failed), `UserRole` (Moderator, Admin), `PluginKind` (flags: Factor, Solver, Widget, which can be combined).

Rules:

- Aggregates reference each other by `Guid` only, never through navigation properties across boundaries.
- Roots are `sealed`, have private setters and a private EF constructor, and are created through a static
  `Create(...)` that enforces invariants. State changes go through intent-named methods, not property setters.
- Timestamps (`CreatedAt`, `UpdatedAt`) have `internal` setters and are set only by `AppDbContext`.
- Value objects inherit `ValueObject` (equality by components). No `record`.

### Glossary

| Ukrainian | Code |
| :--- | :--- |
| графік (електропостачання) | `Schedule` |
| відключення / слот | `ScheduleSlot` |
| область | `Region` |
| сектор мережі | `GridSector` |
| черга споживачів | `ConsumerQueue` |
| чинник | `Factor` / `IScheduleFactor` |
| вага чинника | `FactorWeight` |
| алгоритм | `Solver` / `IScheduleSolver` |
| розрахунок | `ScheduleCalculationJob` |
| плагін | `Plugin` |

## Schedule generation

A run plans from the current minute to the end of the horizon, in the `Europe/Kyiv` time zone.

- **Deficit.** `RequiredOutageLoadMw = max(0, total queue load - region capacity)`. It is handed to the solver
  as the load that has to be off in every slot. A region with enough capacity gets no outages.
- **Now.** The slot in progress is planned whole and then cut at "now": its past part stays and a running
  outage is shortened. Slots beyond the horizon lose outages that have not started.
- **Critical consumers.** Never switched off by the built-in solvers unless *allow critical cuts* is on, and
  then only as a last resort.
- **Warnings.** Slots where the deficit could not be covered are reported as job warnings.
- **Failure.** If the active algorithm is missing or disabled, the job fails visibly and the existing
  schedules stay as they are.

Triggers: the daily time, startup, a capacity change, a factor weight or switch change, a plugin on or off, a
change of the active algorithm, and the manual `POST /api/Schedules/generate`. Automatic triggers can be turned
off in Settings; the manual one always works.

## Factors and solvers

### Built-in factors

A factor returns a **tolerance** per slot from 0 (an outage here hurts) to 1 (an outage here is fine).

| Key | Idea | Default weight |
| :--- | :--- | :--- |
| `weather` | Forecast temperature (Open-Meteo, cached): the further from the comfortable temperature (20 °C by default, a setting), the lower the tolerance. Neutral 0.5 when no forecast is available | 0.4 |
| `public-holidays` | Ukrainian public holidays (built into the code) | 0.6 |
| `day-type` | Weekends tolerate outages better than workdays | 0.5 |
| `night-hours` | The night (22:00 to 06:00 by default, a setting) tolerates outages better | 0.8 |

Weights are stored in the database and edited by moderators. A factor with weight 0 or switched off is not
evaluated.

### Built-in solvers

| Key | Strategy |
| :--- | :--- |
| `round-robin-fairness` (default) | Picks the best tolerated slots and rotates queues across them so outages are shared evenly |
| `weighted-greedy` | For each slot chooses the cheapest queues: where tolerance is low, lower-priority queues are cut first; where it is high, queues that were cut least so far go first |

## Plugins

A plugin is a .NET DLL that references `PowerScheduler.PluginContract` and contains public classes with a
**public parameterless constructor** implementing `IScheduleFactor`, `IScheduleSolver`, `IDashboardWidget` and/or
`IPluginSettings` (any mix).

### The contract

```csharp
public interface IScheduleFactor
{
    string Key { get; }                                       // unique, kebab-case
    IReadOnlyDictionary<string, string> DisplayNames { get; } // "uk" and "en", both required
    double DefaultWeight { get; }
    Task<FactorResult> EvaluateAsync(FactorContext context, CancellationToken cancellationToken);
}

public interface IScheduleSolver
{
    string Key { get; }
    IReadOnlyDictionary<string, string> DisplayNames { get; }
    Task<SchedulingSolution> SolveAsync(SchedulingProblem problem, CancellationToken cancellationToken);
}
```

| Type | Highlights |
| :--- | :--- |
| `FactorContext` | `RegionId`, `RegionCode`, `TimeZone`, `Period`, `Slots`, plus `Logger` (category `Plugin.<key>`) and `Http` |
| `FactorResult` / `SlotScore` | One `SlotScore { SlotIndex, Tolerance }` per slot |
| `SchedulingProblem` | Region data, `CapacityMw`, `TotalLoadMw`, `RequiredOutageLoadMw`, `Slots`, `Queues`, `FactorScores` (with weights), `AllowCriticalCuts` |
| `QueueDescriptor` | `QueueId`, `GridSectorId`, `Number`, `PriorityLevel`, `LoadMw` |
| `SchedulingSolution` | `Assignments` (`QueueId`, `SlotIndex`) and `Warnings` |
| `PluginSettings` | The values an admin set for the plugin: `GetString`, `GetNumber`, `GetBool`; also in `FactorContext.Settings` and `SchedulingProblem.Settings` |

### Example: a weekend factor

```csharp
using NodaTime;
using PowerScheduler.PluginContract;

[assembly: PluginDisplayName("Вихідні", "Weekend")]

public sealed class WeekendFactor : IScheduleFactor
{
    public string Key => "weekend";

    public IReadOnlyDictionary<string, string> DisplayNames { get; } = new Dictionary<string, string>
    {
        ["uk"] = "Вихідні",
        ["en"] = "Weekend"
    };

    public double DefaultWeight => 0.5;

    public Task<FactorResult> EvaluateAsync(FactorContext context, CancellationToken cancellationToken)
    {
        var scores = context.Slots.Select(slot =>
        {
            var day = slot.Interval.Start.InZone(context.TimeZone).DayOfWeek;
            var weekend = day is IsoDayOfWeek.Saturday or IsoDayOfWeek.Sunday;
            return new SlotScore { SlotIndex = slot.Index, Tolerance = weekend ? 1.0 : 0.0 };
        }).ToList();

        return Task.FromResult(new FactorResult { FactorKey = Key, Scores = scores });
    }
}
```

### Dashboard widgets and settings

A plugin can add blocks to the dashboard and a settings card to the Settings page. It only **describes** them;
the site draws them, so a plugin never ships markup or JavaScript.

- `IDashboardWidget`: `Key`, `DisplayNames` (title), `Size` and
  `BuildAsync(WidgetContext, CancellationToken)`, which returns one of `StatWidgetContent` (a number),
  `TableWidgetContent`, `BarChartWidgetContent` or `TextWidgetContent`. `Size` is `Small` (a 1x1 cell: one value
  or a short text) or `Half`/`Full` (both a large 3x2 block, only for a chart, a table or a longer list). A
  `StatWidgetContent` must be small; a table or a chart must not be. The caption of a stat is the widget title
  unless `Label` is set (an empty `Label` is fine), and `Hint` is only for a detail that really matters. `WidgetContext` has the
  language (`uk` or `en`), the time, a read-only snapshot of every region and its queues, the plugin's
  `Settings`, a `Logger` and the guarded `Http`.
- The server caches a widget for 60 seconds and cuts a build off after 5 seconds; a widget that throws or is
  too slow shows "Widget unavailable" and does not affect the others. Table, bar and text sizes are limited.
  Widgets are open to everyone, like the dashboard.
- `IPluginSettings`: a list of `SettingField` (`Text`, `Number` with min and max, `Toggle`, `Select`,
  `Secret`), with names in both languages. Only an admin can change the values, staff can read them, and
  secrets are stored encrypted and never sent to the browser. Changing them rebuilds the schedules when the
  plugin has factors or algorithms. Values are kept when the plugin is switched off.
- The built-in **Night hours** and **Weather** plugins use the same mechanism: night start and end hours, the
  comfortable temperature and its extreme deviation, and a small *Weather in Ukraine* card (one value: the
  average temperature over the regions and how it feels).
- On the dashboard the **Widgets** button switches each widget (the built-in ones too) on and off; a plugin widget
  shows its plugin name in grey. The choice is kept in the browser; a new widget appears switched on.
- The dashboard is an 8-column grid on a wide screen: the map takes 5 columns and 4 rows on the left, and the
  widgets fill the 3 columns on the right, which grow downwards. A row is 160 px (`--ps-row`), a small widget is
  1x1 and a large one 3x2. The order is fixed: built-in small, plugin small, built-in large (*Top regions*),
  plugin large. Without the map the widgets use all 8 columns. On a phone: the map, the small widgets two
  across, then the large ones one by one.
- The chat can write widgets and settings too (`kind` `widget`); the test run builds the widget once per language
  on made-up data, checks what it returns and that its size fits it.

### Loading and lifecycle

- Upload a DLL (and its dependencies) in the Plugins page, or drop it into `Plugins:Folder`. Files are scanned
  at startup and on upload; **no restart** is needed.
- Each plugin loads into its own `AssemblyLoadContext`, so it can be unloaded on delete.
- The built-in plugins are entries in the same registry (marked `IsBuiltIn`, no DLL): they claim their keys first,
  can be switched off like any other and use the same settings and widgets.
- Names are required in Ukrainian and English, both on the types (`DisplayNames`) and on the assembly
  (`[assembly: PluginDisplayName("укр", "eng")]`). A plugin missing any of them is not loaded and its card
  says why.
- Admins can enable, disable, download and delete plugins. Switching one takes effect immediately and
  triggers a regeneration.
- Plugin factors reach the network only through `FactorContext.Http`: public addresses only (loopback,
  private, link-local and cloud-metadata addresses and redirects to them are refused, checked at connect
  time), 10 s per request, 1 MB per response.

> **Trust.** An enabled plugin runs in the server process. Only admins can add plugins, and reading the code
> before enabling it is the real protection. See [AI-written plugins](#ai-written-plugins) for what the
> analyzer does and does not guarantee.

## AI assistant

A floating button (bottom right) opens the assistant. It exists only when the AI connection (URL, key and
model) is configured in Settings.

- `POST /api/Chat/stream` streams server-sent events: the text so far, approval requests, a final event, or an
  error code. The server keeps no conversation; the browser sends the last 20 messages each time.
- `ChatService` uses `Microsoft.Extensions.AI` with an OpenAI-compatible client, at most 5 tool calls in a
  row, and a structured reply (`text`, `followUps`).
- **Rate limit:** 10 messages per minute per IP for anonymous visitors, 30 per minute per user.
- **Tools depend on the caller's role**, chosen on the server:

| Role | Tools |
| :--- | :--- |
| Everyone | Public outage reads: overview, regions with outages, region status, upcoming changes, region schedule |
| Moderator | + read capacity, factors, algorithms, plugins, calculations, settings; change capacity, factor weights, active algorithm, generation and generation settings |
| Admin | + switch plugins, edit sectors and queues, write plugins |

- Every change is an approval-required function: the user confirms a card in the browser first, and the
  action is logged. The AI connection and user accounts can never be changed through the chat.

### AI-written plugins

An admin can describe a factor, an algorithm or a widget; the assistant writes C#. One request may provide
several kinds together (`kind` is a list such as `factor,widget`): one public class of each listed kind and none
of an unlisted one, plus at most one settings class. The server:

1. Compiles it with Roslyn.
2. Runs a source analyzer that allows only a safe subset of APIs (System collections, LINQ, text, NodaTime and
   the plugin contract) and rejects reflection, `typeof`, native code and assembly attributes.
3. After the admin confirms the card showing the **whole code**, runs a smoke test (contract and key checks,
   one run of every component on a made-up problem under a timeout; a widget's size must fit what it returns).
4. Stores it as `ai-<key>.dll`, **switched off**. Limits: 200 lines, 20 KB. The SHA-256 of the source is logged.

The analyzer is a filter, not a sandbox.

## REST API

Interactive reference: `/scalar` (Development). Lists are paginated with `page` and `pageSize` (1 to 100) and
return `PagedResult<T>`. Enums are strings, durations are `H:mm:ss`, instants are ISO-8601.

| Area | Endpoints | Access |
| :--- | :--- | :--- |
| Auth | `POST /api/auth/login`, `POST /api/auth/refresh` | anonymous |
| Overview | `GET /api/overview`, `GET /api/overview/map[/{regionId}]` | anonymous |
| Regions | `GET /api/regions[/{id}]` | anonymous (regions are fixed; no writes) |
| Grid sectors | `GET/POST/PUT/DELETE /api/gridsectors` | read anonymous, write admin |
| Consumer queues | `GET/POST/PUT/DELETE /api/consumerqueues` | read anonymous, write admin |
| Schedules | `GET /api/schedules[/{id}]` | anonymous |
| Schedules | `POST /api/schedules/generate` | moderator, admin |
| Calculations | `GET /api/calculations[/{id}]` (filters: `regionId`, `status`) | anonymous |
| Factors | `GET /api/factors[/{id}]`, `PUT /api/factors/{id}/weight` | read anonymous, write moderator+ |
| Algorithms | `GET /api/algorithms`, `PUT /api/algorithms/active` | read anonymous, write moderator+ |
| Capacity | `GET /api/capacity`, `PUT /api/capacity/{regionId}` | moderator, admin |
| Settings | `GET /api/settings`, `PUT /api/settings/generation`, `POST /api/settings/reset-generation` | moderator, admin |
| Settings | `PUT /api/settings/ai`, `POST /api/settings/ai/models` | admin |
| Plugins | `GET /api/plugins[/{id}]`, `GET /api/plugins/{id}/download` | moderator, admin |
| Plugins | `POST /api/plugins/upload`, `POST /api/plugins/{id}/enable`, `/disable`, `DELETE /api/plugins/{id}` | admin |
| Users | `GET/POST /api/users`, `DELETE /api/users/{id}` | admin |
| Chat | `GET /api/chat/status`, `POST /api/chat/stream` | anonymous (rate limited; tools by role) |

Login example:

```bash
curl -X POST https://localhost:PORT/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"Admin12345!"}'
# { "accessToken": "...", "refreshToken": "...", ... }

curl -X POST https://localhost:PORT/api/schedules/generate \
  -H "Authorization: Bearer <accessToken>"
```

Errors use RFC 7807 problem details. Validation failures return `400`, state conflicts `409`.

## Web console

`PowerScheduler.Web` is a React single-page app. In development Vite proxies `/api` to the WebApi (the
backend has no CORS).

| Role | Sees |
| :--- | :--- |
| Anonymous | Dashboard: read-only map of Ukraine, top regions chart, region drawer |
| Moderator | + Schedules, Calculations, Factors, Algorithms, Capacity, Settings (read-only) |
| Admin | + Regions, Plugins, Users, editing the AI settings |

Notes:

- Server state lives in React Query; Zustand holds the auth session.
- The access token stays in memory, the refresh token in `localStorage`. A `401` triggers one refresh and a retry.
- All times are shown in `Europe/Kyiv`. Wire strings from NodaTime are parsed in one place, `src/shared/time`.
- The map is bundled (`ukraine.topo.json`) and joined to regions by `Region.Code` (ISO 3166-2:UA).
- Languages: Ukrainian (default) and English. Every string goes into both `uk.ts` and `en.ts`; `en` is typed
  against `uk`. The theme is dark only.
- There are no frontend tests; the gate is `pnpm typecheck && pnpm lint && pnpm build`.

See [`PowerScheduler.Web/README.md`](PowerScheduler.Web/README.md) for details.

## Code conventions

**C#**

- File-scoped namespaces, collection expressions `[...]`, explicit constructors with `private readonly` fields
  (`_camelCase`), DTOs as classes with `required` + `init`.
- Nullable warnings are errors; `!` appears only in EF `= null!;` initializers.
- Every async method ends with `Async` and takes `CancellationToken` last, passing it on.
- `DateTime` and `DateTimeOffset` are banned (`BannedSymbols.txt`). Use NodaTime (`Instant`, `LocalDate`,
  `Interval`, `Duration`, `ZonedDateTime`) and inject `IClock` for "now".
- No `record`s and no primary constructors.
- Entity mapping uses `IEntityTypeConfiguration<T>`, not data annotations.
- Factor and solver keys are lowercase kebab-case and unique.

**API**

- Controllers only (`[ApiController]`, `[Route("api/[controller]")]`); no Minimal APIs, no CORS.
- Controllers take `Request` DTOs and return `Response` DTOs, never domain objects.
- Write endpoints are guarded by `[Authorize(Roles = ...)]`.
- Classes ending in `Service` in Application are registered by Scrutor as scoped, under their interfaces.

Many of these rules are enforced by tests (`SourceRulesTests`, `AsyncConventionTests`, `ArchitectureTests`), so
a red build names the violation.

## Testing

```bash
dotnet test
```

xUnit v3 with Shouldly. The suite covers:

| Area | Examples |
| :--- | :--- |
| Domain | Aggregate invariants without a database (regions, schedules, users, settings, jobs, plugins, factors) |
| Features | Slices against the database model: calculations, solvers, factors, holidays, weather cache, plugins, plugin authoring, chat, capacity and settings, overview, demo data, localized names |
| API | Conventions, auth infrastructure, composition |
| Architecture | Layer dependencies, `PluginContract` isolation, sealed entities, async and source rules |

## Project layout

```
PowerScheduler/
├── PowerScheduler.slnx
├── Directory.Build.props         # warnings-as-errors for nullable, banned APIs
├── BannedSymbols.txt
├── PowerScheduler.AppHost/       # Aspire: Postgres + WebApi + Vite frontend
├── PowerScheduler.ServiceDefaults/
├── PowerScheduler.Domain/
│   ├── Entities/                 # aggregates + Shared/ (Entity, ValueObject, DomainException)
│   └── Enums/
├── PowerScheduler.PluginContract/
├── PowerScheduler.Application/
│   ├── Database/                 # AppDbContext, Configurations/, Migrations/
│   ├── Common/                   # PagedResult, DeleteResult, shared types
│   └── Features/                 # one folder per feature slice
├── PowerScheduler.WebApi/
│   ├── Controllers/
│   ├── Infrastructure/           # auth, workers, exception handler, model binding
│   └── Program.cs
├── PowerScheduler.Web/           # React console
│   └── src/{app,features,shared,styles}
└── PowerScheduler.Tests/
```

Database migrations live in `PowerScheduler.Application/Database/Migrations` and are applied on startup.
