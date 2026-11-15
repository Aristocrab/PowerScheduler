export const ACCENT = '#3b82f6'

/** Dimmed, low-contrast base so the glowing hotspots stand out. */
export const MAP_BASE_FILL = 'rgba(255, 255, 255, 0.045)'
export const MAP_BASE_STROKE = 'rgba(255, 255, 255, 0.09)'

/** Region tint grows with the share of queues without power (0..1). */
export function regionTint(share: number): string {
  const clamped = Math.min(1, Math.max(0, share))
  return `rgba(59, 130, 246, ${(0.05 + clamped * 0.22).toFixed(3)})`
}

/** Hotspot core radius in map units: grows with the square root of outage load (MW). */
export function hotspotRadius(outageLoadMw: number, maxLoadMw: number): number {
  if (outageLoadMw <= 0 || maxLoadMw <= 0) return 0
  return 7 + 15 * Math.sqrt(outageLoadMw / maxLoadMw)
}

export const LEGEND_STOPS = [0, 0.25, 0.5, 0.75, 1] as const
