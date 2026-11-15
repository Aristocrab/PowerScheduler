/** Regions that have no backend data: a solid, nearly flat dark grey. */
export const NO_DATA_GRADIENT: [string, string] = ['#1f1f1f', '#262626']
/** Separator between adjacent oblasts, same as the canvas so they read as solid tiles. */
export const MAP_SEPARATOR = '#0d0d0d'

// The accent blue rgb(59, 130, 246) is hsl(217, 91%, 60%). The map keeps exactly that saturation and
// brightness and only turns the hue: green (130) at 0% of queues without power, through yellow, to red (0).
const SATURATION = 91
const LIGHTNESS_FROM = 56
const LIGHTNESS_TO = 64
const GREEN_HUE = 130
const RED_HUE = 0

/** Gradient start/end colours for the share of queues without power (0..1). */
export function regionGradient(share: number): [string, string] {
  const amount = Math.min(1, Math.max(0, share))
  const hue = Math.round(GREEN_HUE + (RED_HUE - GREEN_HUE) * amount)
  return [`hsl(${hue} ${SATURATION}% ${LIGHTNESS_FROM}%)`, `hsl(${hue} ${SATURATION}% ${LIGHTNESS_TO}%)`]
}

export const LEGEND_STOPS = [0, 0.25, 0.5, 0.75, 1] as const
