import { DateTime, Settings } from 'luxon'
import type { Iso } from '@/shared/api/types'

// The single boundary where NodaTime wire strings meet Luxon. Everything is shown in Kyiv time.
export const ZONE = 'Europe/Kyiv'
Settings.defaultZone = ZONE

export function parseInstant(value: Iso): DateTime {
  return DateTime.fromISO(value, { zone: 'utc' }).setZone(ZONE)
}

export function formatDateTime(value: Iso | null | undefined, locale: string): string {
  if (!value) return '—'
  return parseInstant(value).setLocale(locale).toLocaleString(DateTime.DATETIME_SHORT)
}

export function formatTime(value: Iso | null | undefined, locale: string): string {
  if (!value) return '—'
  return parseInstant(value).setLocale(locale).toLocaleString(DateTime.TIME_24_SIMPLE)
}
