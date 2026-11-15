import {
  IconBolt,
  IconCalendarEvent,
  IconCalendarStats,
  IconCpu,
  IconLayoutDashboard,
  IconMapPin,
  IconPuzzle,
  IconUsers,
  IconAdjustments,
} from '@tabler/icons-react'
import type { ComponentType } from 'react'
import type { UserRole } from '@/shared/api/types'
import { isAdmin, isModerator } from '@/shared/auth/session'

export type Access = 'anonymous' | 'moderator' | 'admin'

export interface NavItem {
  path: string
  labelKey: string
  icon: ComponentType<{ size?: number }>
  access: Access
}

export const NAV_ITEMS: NavItem[] = [
  { path: '/', labelKey: 'nav.dashboard', icon: IconLayoutDashboard, access: 'anonymous' },
  { path: '/schedules', labelKey: 'nav.schedules', icon: IconCalendarStats, access: 'moderator' },
  { path: '/calculations', labelKey: 'nav.calculations', icon: IconCpu, access: 'moderator' },
  { path: '/factors', labelKey: 'nav.factors', icon: IconAdjustments, access: 'moderator' },
  { path: '/holidays', labelKey: 'nav.holidays', icon: IconCalendarEvent, access: 'moderator' },
  { path: '/regions', labelKey: 'nav.regions', icon: IconMapPin, access: 'admin' },
  { path: '/plugins', labelKey: 'nav.plugins', icon: IconPuzzle, access: 'admin' },
  { path: '/users', labelKey: 'nav.users', icon: IconUsers, access: 'admin' },
]

export const BRAND_ICON = IconBolt

export function canAccess(access: Access, role: UserRole | null): boolean {
  if (access === 'anonymous') return true
  if (access === 'moderator') return isModerator(role)
  return isAdmin(role)
}

export function visibleNav(role: UserRole | null): NavItem[] {
  return NAV_ITEMS.filter((item) => canAccess(item.access, role))
}
