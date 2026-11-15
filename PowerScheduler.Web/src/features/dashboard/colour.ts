/** Regions that have no backend data: a solid, nearly flat dark grey. */
export const NO_DATA_GRADIENT: [string, string] = ['#1f1f1f', '#262626']
/** Separator between adjacent oblasts, same as the canvas so they read as solid tiles. */
export const MAP_SEPARATOR = '#0d0d0d'

const GREEN_HUE = 130
const RED_HUE = 0

/**
 * Gradient start/end colours for the share of queues without power (0..1): green at 0%, through yellow, to red
 * at 100%. The hue carries the meaning; each region is only a small gradient (two lightnesses of that hue).
 */
export function regionGradient(share: number): [string, string] {
  const amount = Math.min(1, Math.max(0, share))
  const hue = Math.round(GREEN_HUE + (RED_HUE - GREEN_HUE) * amount)
  return [`hsl(${hue} 62% 34%)`, `hsl(${hue} 68% 46%)`]
}

export const LEGEND_STOPS = [0, 0.25, 0.5, 0.75, 1] as const
