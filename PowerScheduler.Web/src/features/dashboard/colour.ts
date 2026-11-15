/** Regions that have no backend data: a solid dark grey. */
export const NO_DATA_FILL = '#1f1f1f'
/** Separator between adjacent oblasts, same as the canvas so they read as solid tiles. */
export const MAP_SEPARATOR = '#0d0d0d'
/** Outline of a selected region that has no data (it has no colour to darken). */
export const SELECTED_STROKE = '#0092CC'

/** The same colour, darker: the outline of the selected region. */
export function darken(hex: string, factor = 0.55): string {
  const channel = (start: number) =>
    Math.round(parseInt(hex.slice(start, start + 2), 16) * factor)
      .toString(16)
      .padStart(2, '0')
  return `#${channel(1)}${channel(3)}${channel(5)}`
}

/**
 * The map uses exactly these five colours, in steps and never blended: the share of queues without power
 * is cut into five equal bands (0-20%, 20-40%, 40-60%, 60-80%, 80-100%).
 */
export const BANDS = [
  { colour: '#2EAA4F', label: '0–20%' }, // green
  { colour: '#9DC43A', label: '20–40%' }, // yellow-green
  { colour: '#DCD427', label: '40–60%' }, // yellow
  { colour: '#F7882A', label: '60–80%' }, // orange
  { colour: '#FF3333', label: '80–100%' }, // red
] as const

/** The solid colour for the share of queues without power (0..1). */
export function regionColour(share: number): string {
  const clamped = Math.min(1, Math.max(0, share))
  const band = Math.min(BANDS.length - 1, Math.floor(clamped * BANDS.length))
  return BANDS[band]?.colour ?? NO_DATA_FILL
}
