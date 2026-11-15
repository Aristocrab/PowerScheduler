/** Regions that have no backend data: a solid, nearly flat dark grey. */
export const NO_DATA_GRADIENT: [string, string] = ['#1f1f1f', '#262626']
/** Separator between adjacent oblasts, same as the canvas so they read as solid tiles. */
export const MAP_SEPARATOR = '#0d0d0d'

// Muted and dark at the calm end, brighter and more saturated towards the alarming end (the same
// brightness curve the blue map had). Each stop is a small gradient: [start, end].
const GREEN: [string, string] = ['#1b3a2b', '#27573f']
const AMBER: [string, string] = ['#6b5420', '#a3822c']
const RED: [string, string] = ['#c42b2b', '#f26464']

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

/**
 * Gradient start/end colours for the share of queues without power (0..1): green at 0%, through amber at 50%,
 * to red at 100%.
 */
export function regionGradient(share: number): [string, string] {
  const amount = Math.min(1, Math.max(0, share))
  const [from, to, local] = amount < 0.5 ? [GREEN, AMBER, amount * 2] : [AMBER, RED, (amount - 0.5) * 2]
  return [mix(from[0], to[0], local), mix(from[1], to[1], local)]
}

export const LEGEND_STOPS = [0, 0.25, 0.5, 0.75, 1] as const
