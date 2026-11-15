/** Map fill for the share of queues without power: 0 = green, 1 = red (hue 140 -> 0). */
export function shareColour(share: number): string {
  const clamped = Math.min(1, Math.max(0, share))
  const hue = Math.round(140 * (1 - clamped))
  const lightness = 38 + Math.round(clamped * 8)
  return `hsl(${hue} 62% ${lightness}%)`
}

export const NO_DATA_FILL = 'var(--mantine-color-default-hover)'

export const LEGEND_STOPS = [0, 0.25, 0.5, 0.75, 1] as const
