/** Regions that have no backend data: a solid, nearly flat dark grey. */
export const NO_DATA_GRADIENT: [string, string] = ['#1f1f1f', '#262626']
/** Separator between adjacent oblasts, same as the canvas so they read as solid tiles. */
export const MAP_SEPARATOR = '#0d0d0d'

// The map palette. Green (0% of queues without power), sulphur yellow (50%) and hyper red (100%) make the
// scale; sky blue marks the selected region.
const GREEN = '#779933'
const YELLOW = '#DCD427'
const RED = '#FF3333'
export const SELECTED_STROKE = '#0092CC'

function hexToRgb(hex: string): [number, number, number] {
  const value = parseInt(hex.slice(1), 16)
  return [(value >> 16) & 255, (value >> 8) & 255, value & 255]
}

function mix(a: string, b: string, amount: number): string {
  const [ar, ag, ab] = hexToRgb(a)
  const [br, bg, bb] = hexToRgb(b)
  const channel = (x: number, y: number) => Math.round(x + (y - x) * amount)
  const toHex = (n: number) => n.toString(16).padStart(2, '0')
  return `#${toHex(channel(ar, br))}${toHex(channel(ag, bg))}${toHex(channel(ab, bb))}`
}

/**
 * Gradient start/end colours for the share of queues without power (0..1): the palette colour for that share,
 * as a small gradient from a slightly darker to a slightly lighter tone of it.
 */
export function regionGradient(share: number): [string, string] {
  const amount = Math.min(1, Math.max(0, share))
  const base = amount < 0.5 ? mix(GREEN, YELLOW, amount * 2) : mix(YELLOW, RED, (amount - 0.5) * 2)
  return [mix(base, '#000000', 0.14), mix(base, '#ffffff', 0.08)]
}

export const LEGEND_STOPS = [0, 0.25, 0.5, 0.75, 1] as const
