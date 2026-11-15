# PowerScheduler

Adaptive rescheduling of power supply outage schedules (графіки електропостачання) for a region.
Schedules are built from weighted **factors** (weather, holidays, day type, night hours, ...) and
**solvers** (scheduling algorithms). Both can be extended with DLL plugins.

See `AGENTS.md` for architecture and conventions.

## Run

Start the stack with the Aspire CLI (Postgres + WebApi); never `dotnet run` the AppHost.

```
aspire start
aspire wait webapi
aspire describe
```

API docs (Scalar) are available at `/scalar` in Development. Migrations are applied on startup, and the
first admin is seeded from the `SeedAdmin:Username` / `SeedAdmin:Password` settings.

```
dotnet build
dotnet test
```

## API overview

| Area | Endpoints | Access |
| :--- | :--- | :--- |
| Auth | `POST /api/auth/login`, `POST /api/auth/refresh` | anonymous |
| Users | `/api/users` | admin |
| Regions, grid sectors, queues | `/api/regions`, `/api/gridsectors`, `/api/consumerqueues` | read anonymous, write admin |
| Factors | `GET /api/factors`, `PUT /api/factors/{id}/weight` | read anonymous, write moderator+ |
| Public holidays | `/api/publicholidays` | read anonymous, write moderator+ |
| Schedules | `/api/schedules` (+ slots, constraints, `POST {id}/publish`) | published read anonymous, drafts and write moderator+ |
| Calculations | `POST /api/calculations`, `GET /api/calculations[/{id}]`, `GET /api/calculations/solvers` | read anonymous, start moderator+ |
| Plugins | `GET /api/plugins`, `POST /api/plugins/{id}/enable`, `POST /api/plugins/{id}/disable` | admin |
| Overview | `GET /api/overview`, `GET /api/overview/map[/{regionId}]` | anonymous |

List endpoints are paginated with `page` and `pageSize` (1..100).

### Calculations

`POST /api/calculations` creates a `ScheduleCalculationJob` for a **draft** schedule and returns
`202 Accepted`. A hosted worker runs the jobs one at a time; poll `GET /api/calculations/{id}` until the
status is `Succeeded` or `Failed`.

```json
{
  "scheduleId": "…",
  "solverKey": "round-robin-fairness",
  "slotLength": "01:00:00",
  "outageSlotsPerQueue": 4,
  "maxConcurrentQueues": 2
}
```

The worker evaluates every enabled factor (weight > 0), builds a `SchedulingProblem`, runs the solver and
replaces the slots of the schedule with the result (adjacent slots of one queue are merged into one outage).
Constraint violations and unmet demand are reported as job `warnings`; the schedule stays a draft until a
moderator publishes it. Critical-priority queues are never switched off by the built-in solvers.
Jobs interrupted by a restart are marked `Failed`; jobs still pending are re-queued on startup.

Built-in solvers:

| Key | Strategy |
| :--- | :--- |
| `weighted-greedy` | Fills the best tolerated slots first, favouring queues with the most unmet demand |
| `round-robin-fairness` | Picks the best tolerated slots and rotates queues across them so outages are shared evenly |

Built-in factors: `weather`, `public-holidays`, `day-type`, `night-hours`.

## Plugins

A plugin is a .NET DLL that references `PowerScheduler.PluginContract` and contains public classes with a
**public parameterless constructor** implementing `IScheduleFactor` and/or `IScheduleSolver`.

1. Put the DLL (and its dependencies) in the plugins folder (`Plugins:Folder`, default `plugins` next to the
   WebApi content root).
2. Restart the application. Each DLL is loaded into its own `AssemblyLoadContext`; the plugin contract and
   NodaTime always come from the host.
3. Factors and solvers are registered by key. Keys must be lowercase kebab-case and unique: a key that is
   invalid or already taken (including built-in keys) is skipped and reported in the plugin's logged warnings.
4. New factors get their `DefaultWeight` as a moderator-editable weight. An admin can enable or disable a
   plugin through `/api/plugins`; the factors and solvers of a disabled plugin are ignored by calculations.

`GET /api/plugins` shows each plugin file with its keys, whether it loaded, and the load error if not.
