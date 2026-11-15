export const ACCENT = '#3b82f6'

/** Regions that have no backend data: a solid, nearly flat dark grey. */
export const NO_DATA_GRADIENT: [string, string] = ['#1f1f1f', '#262626']
/** Separator between adjacent oblasts, same as the canvas so they read as solid tiles. */
export const MAP_SEPARATOR = '#0d0d0d'

// Low share = deep muted blue, high share = bright blue. Each region is a small blue-to-blue gradient.
const LOW: [string, string] = ['#1b2a4a', '#27427f']
const HIGH: [string, string] = ['#2457d6', '#5aa0ff']

function hexToRgb(hex: string): [number, number, number] {
  const value = parseInt(hex.slice(1), 16)
  return [(value >> 16) & 255, (value >> 8) & 255, value & 255]
}

function mix(a: string, b: string, amount: number): string {
  const [ar, ag, ab] = hexToRgb(a)
  const [br, bg, bb] = hexToRgb(b)
  const channel = (x: number, y: number) => Math.round(x + (y - x) * amount)
  return `rgb(${channel(ar, br)} ${channel(ag, bg)} ${channel(ab, bb)})`
}

/** Gradient start/end colours for the share of queues without power (0..1). */
export function regionGradient(share: number): [string, string] {
  const amount = Math.min(1, Math.max(0, share))
  return [mix(LOW[0], HIGH[0], amount), mix(LOW[1], HIGH[1], amount)]
}

/** Hotspot core radius in map units: grows with the square root of outage load (MW). */
export function hotspotRadius(outageLoadMw: number, maxLoadMw: number): number {
  if (outageLoadMw <= 0 || maxLoadMw <= 0) return 0
  return 7 + 15 * Math.sqrt(outageLoadMw / maxLoadMw)
}

export const LEGEND_STOPS = [0, 0.25, 0.5, 0.75, 1] as const
