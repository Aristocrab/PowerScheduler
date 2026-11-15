import { DateTime, Duration, Settings } from 'luxon'
import type { DurationString, Iso, IsoDate } from '@/shared/api/types'

// The single boundary where NodaTime wire strings meet Luxon. Everything is shown in Kyiv time.
export const ZONE = 'Europe/Kyiv'
Settings.defaultZone = ZONE

export function parseInstant(value: Iso): DateTime {
  return DateTime.fromISO(value, { zone: 'utc' }).setZone(ZONE)
}

export function parseDate(value: IsoDate): DateTime {
  return DateTime.fromISO(value, { zone: ZONE })
}

/** Instant wire string for a Kyiv wall-clock DateTime. */
export function toInstant(value: DateTime): Iso {
  return value.toUTC().toISO() ?? ''
}

export function toLocalDate(value: DateTime): IsoDate {
  return value.toISODate() ?? ''
}

export function formatDateTime(value: Iso | null | undefined, locale: string): string {
  if (!value) return '—'
  return parseInstant(value).setLocale(locale).toLocaleString(DateTime.DATETIME_SHORT)
}

export function formatTime(value: Iso | null | undefined, locale: string): string {
  if (!value) return '—'
  return parseInstant(value).setLocale(locale).toLocaleString(DateTime.TIME_24_SIMPLE)
}

export function formatDate(value: IsoDate, locale: string): string {
  return parseDate(value).setLocale(locale).toLocaleString(DateTime.DATE_MED)
}

/** The API writes Durations as `-H:mm:ss.FFFFFFFFF`; hours are not folded into days. */
export function parseDuration(value: DurationString): Duration {
  const negative = value.startsWith('-')
  const [hours = '0', minutes = '0', seconds = '0'] = value.replace('-', '').split(':')
  const result = Duration.fromObject({ hours: Number(hours), minutes: Number(minutes), seconds: Number(seconds) })
  return negative ? result.negate() : result
}

export function toDurationString(totalMinutes: number): DurationString {
  const hours = Math.floor(totalMinutes / 60)
  const minutes = totalMinutes % 60
  return `${hours}:${String(minutes).padStart(2, '0')}:00`
}

export function formatDuration(value: DurationString): string {
  const minutes = Math.round(parseDuration(value).as('minutes'))
  const h = Math.floor(minutes / 60)
  const m = minutes % 60
  return h > 0 ? (m > 0 ? `${h}h ${m}m` : `${h}h`) : `${m}m`
}

/** Mantine date pickers use `YYYY-MM-DD HH:mm:ss` strings; they mean Kyiv wall-clock time. */
export function fromPicker(value: string | null): Iso | null {
  if (!value) return null
  const parsed = DateTime.fromSQL(value, { zone: ZONE })
  return parsed.isValid ? toInstant(parsed) : null
}

export function toPicker(value: Iso): string {
  return parseInstant(value).toFormat('yyyy-MM-dd HH:mm:ss')
}
