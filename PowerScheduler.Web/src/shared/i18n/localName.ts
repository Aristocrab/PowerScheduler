import type { LocalizedName } from '@/shared/api/types'

/** Picks the name for the current interface language (plugins always provide both). */
export function localName(name: LocalizedName, language: string): string {
  return language === 'en' ? name.en : name.uk
}
