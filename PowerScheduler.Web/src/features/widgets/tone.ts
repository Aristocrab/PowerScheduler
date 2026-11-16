const TONE_COLOUR: Record<string, string | undefined> = {
  good: 'green',
  warning: 'yellow',
  alert: 'azure',
}

/** The colour of a value for a tone a plugin asked for. */
export function toneColour(tone: string | null | undefined): string | undefined {
  return TONE_COLOUR[tone ?? 'normal']
}
