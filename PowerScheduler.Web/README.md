# PowerScheduler.Web

React operations console for PowerScheduler: a Ukraine outage map for everyone, and management pages for
moderators and admins.

## Run

Start the whole system through Aspire from the repository root; it builds the API, Postgres and this app,
and proxies `/api` to the WebApi (the backend has no CORS):

```
aspire start
aspire describe     # shows the frontend and Scalar URLs
```

The Aspire Postgres database is kept between runs (named volume `powerscheduler-postgres-data`, fixed dev password); to start from scratch stop the app and run `docker volume rm powerscheduler-postgres-data`. In Development the seeded admin is `admin` / `Admin12345!`. The 27 regions exist from the first start (they cannot be added or removed), and in Development the app also seeds demo sectors, queues and capacities for them (`Seed:DemoData`), so the dashboard has outages to show right away. Elsewhere every region starts at 1000 MW without queues: an admin adds sectors and queues, then a moderator or admin sets each region's power on the Capacity page. Schedules are generated automatically (daily and on changes), or on demand with the Generate button on the Schedules page; they cannot be created or edited by hand.

## Checks

There are no frontend tests by decision. The gate is:

```
pnpm typecheck && pnpm lint && pnpm build
```

## Layout

- `src/app` — providers, router, shell, top bar, route guard, error pages
- `src/features/<feature>` — `api` hooks and components per feature (dashboard, schedules, calculations,
  factors, algorithms, capacity, regions, plugins, users, settings, auth)
- The theme is dark only (there is no light mode or theme switch).
- `src/shared` — HTTP client with refresh, session store, i18n (`uk` default, `en`), time helpers, UI helpers

## Conventions

- Server state lives only in React Query. Zustand holds the auth session. The left panel is always open.
- The access token stays in memory; the refresh token is in localStorage. A 401 triggers one refresh and a retry.
- All times are shown in `Europe/Kyiv`. NodaTime wire strings are parsed only in `src/shared/time`.
  Durations travel as `H:mm:ss` (hours may exceed 24).
- Wire types are written by hand in `src/shared/api/types.ts`: enums are strings on the wire.
- The dashboard is an 8-column grid (`.ps-dash` in `theme.css`): the map is 5x4, widgets are 1x1 (small) or 3x2
  (large) in the three columns beside it. `Plugin` widgets report `small`, or `half`/`full` (both large).
- The page content scrolls inside `.mantine-AppShell-main`, not the window. Its scrollbar is drawn by
  `src/app/PageScrollbar.tsx` on top of the content (the native one is hidden where there is a mouse), so it
  takes no room.
- Tables use `DataTable` at three quarters of the width on a wide screen; columns have no fixed widths.
- Map shapes are bundled in `src/features/dashboard/data/ukraine.topo.json` and joined to regions on
  `Region.Code`. Regions without a shape are listed under the map instead of drawn.
- Add every user-facing string to both `src/shared/i18n/uk.ts` and `en.ts`; the `en` object is typed against `uk`.

## AI chat

A floating button (bottom right) opens the assistant when the AI is configured (Settings). The answer streams in over `POST /api/Chat/stream` (fetch + server-sent events, `features/chat`); changes proposed by the assistant appear as confirmation cards. The conversation stays when the panel is closed and is cleared by *New conversation* or by signing in or out. Cancelling a card sends nothing; the cancellation goes with the next message. The empty chat offers example requests (`chat.examples`) that only fill the input.

## Access

| Role | Sees |
| :--- | :--- |
| Anonymous | Dashboard (read-only map) |
| Moderator | + Schedules and Calculations (read-only), Factors, Algorithms, Capacity, Settings (read-only) |
| Admin | + Regions, Plugins, Users, and editing the Settings |
