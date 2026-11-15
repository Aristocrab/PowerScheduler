// Dev-only demo data: gives every region its own number of consumer queues (3-6), its own queue loads and
// its own capacity, so the dashboard and schedules have something to show. Safe to run again: regions that
// already have queues are skipped. The Aspire dev database is empty after every start, so run it again then.
//
// Usage:  node scripts/seed-demo.mjs <api base url>      e.g. node scripts/seed-demo.mjs http://localhost:5173
//         (the Vite dev server proxies /api to the API; the seeded dev admin is used)

const base = (process.argv[2] ?? '').replace(/\/$/, '')
if (!base) {
  console.error('Pass the base URL of the app or API, for example: node scripts/seed-demo.mjs http://localhost:5173')
  process.exit(1)
}

// Self-signed dev certificates when talking to the API directly over https.
process.env.NODE_TLS_REJECT_UNAUTHORIZED = '0'

const ADMIN = { username: process.env.SEED_ADMIN ?? 'admin', password: process.env.SEED_PASSWORD ?? 'Admin12345!' }

async function call(method, path, body, token) {
  const response = await fetch(base + path, {
    method,
    headers: { 'Content-Type': 'application/json', ...(token ? { Authorization: `Bearer ${token}` } : {}) },
    body: body === undefined ? undefined : JSON.stringify(body),
  })
  const text = await response.text()
  if (!response.ok) throw new Error(`${method} ${path} -> ${response.status} ${text}`)
  return text ? JSON.parse(text) : null
}

// Small deterministic generator so the same region always gets the same demo data.
function random(seed) {
  let state = [...seed].reduce((sum, ch) => (sum * 31 + ch.charCodeAt(0)) >>> 0, 7)
  return () => {
    state = (state + 0x6d2b79f5) >>> 0
    let t = state
    t = Math.imul(t ^ (t >>> 15), t | 1)
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61)
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296
  }
}

const KINDS = [
  ['Low', 'Промисловість'],
  ['Normal', 'Житловий сектор'],
  ['Normal', 'Торгівля й сервіс'],
  ['High', 'Транспорт і зв’язок'],
  ['Critical', 'Лікарні та водоканал'],
]

const { accessToken: token } = await call('POST', '/api/Auth/login', ADMIN)
const capacity = (await call('GET', '/api/Capacity?pageSize=100', undefined, token)).items
const rows = []

for (const region of capacity) {
  if (Number(region.totalLoadMw) > 0) {
    rows.push([region.name, 'пропущено: вже є черги', '', ''])
    continue
  }

  const next = random(region.code)
  const queueCount = 3 + Math.floor(next() * 4) // 3..6
  const sectorCount = queueCount > 4 ? 2 : 1
  const sectors = []
  for (let s = 1; s <= sectorCount; s++) {
    sectors.push(await call('POST', '/api/GridSectors', { regionId: region.regionId, name: `Сектор ${s}`, capacityMw: 200 }, token))
  }

  let total = 0
  for (let n = 1; n <= queueCount; n++) {
    const [priority, kind] = KINDS[Math.floor(next() * KINDS.length)]
    const loadMw = Math.round((6 + next() * 34) * 2) / 2 // 6..40 MW in steps of 0.5
    total += loadMw
    await call(
      'POST',
      '/api/ConsumerQueues',
      { gridSectorId: sectors[(n - 1) % sectorCount].id, number: n, name: `${kind} ${n}`, priority, loadMw },
      token,
    )
  }

  // Most regions are short of power (50-90% of the load); a few have enough.
  const supply = next() < 0.15 ? 1.05 + next() * 0.2 : 0.5 + next() * 0.4
  const capacityMw = Math.round(total * supply * 2) / 2
  await call('PUT', `/api/Capacity/${region.regionId}`, { capacityMw }, token)
  rows.push([region.name, String(queueCount), total.toFixed(1), `${capacityMw.toFixed(1)} (${capacityMw >= total ? 'вистачає' : `дефіцит ${(total - capacityMw).toFixed(1)}`})`])
}

console.table(rows.map(([region, queues, load, cap]) => ({ 'Область': region, 'Черг': queues, 'Навантаження, МВт': load, 'Потужність, МВт': cap })))
