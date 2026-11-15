import type { UserRole } from '@/shared/api/types'
import { isAdmin, isModerator } from '@/shared/auth/session'

export type Access = 'anonymous' | 'moderator' | 'admin'

export interface NavItem {
  path: string
  labelKey: string
  access: Access
}

export const NAV_ITEMS: NavItem[] = [
  { path: '/', labelKey: 'nav.dashboard', access: 'anonymous' },
  { path: '/schedules', labelKey: 'nav.schedules', access: 'moderator' },
  { path: '/calculations', labelKey: 'nav.calculations', access: 'moderator' },
  { path: '/factors', labelKey: 'nav.factors', access: 'moderator' },
  { path: '/algorithms', labelKey: 'nav.algorithms', access: 'moderator' },
  { path: '/capacity', labelKey: 'nav.capacity', access: 'moderator' },
  { path: '/regions', labelKey: 'nav.regions', access: 'admin' },
  { path: '/plugins', labelKey: 'nav.plugins', access: 'admin' },
  { path: '/users', labelKey: 'nav.users', access: 'admin' },
  // Moderators can read the settings; only admins can change them.
  { path: '/settings', labelKey: 'nav.settings', access: 'moderator' },
]

export function canAccess(access: Access, role: UserRole | null): boolean {
  if (access === 'anonymous') return true
  if (access === 'moderator') return isModerator(role)
  return isAdmin(role)
}

export function visibleNav(role: UserRole | null): NavItem[] {
  return NAV_ITEMS.filter((item) => canAccess(item.access, role))
}
