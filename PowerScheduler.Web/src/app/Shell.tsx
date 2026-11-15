import { AppShell, NavLink, Tooltip } from '@mantine/core'
import { useMediaQuery } from '@mantine/hooks'
import { useTranslation } from 'react-i18next'
import { Outlet, useLocation, useNavigate } from 'react-router'
import { useSession } from '@/shared/auth/session'
import { visibleNav } from './nav'
import { TopBar } from './TopBar'
import { useUiState } from './uiState'

const EXPANDED = 220
const COLLAPSED = 64

export function Shell() {
  const { t } = useTranslation()
  const role = useSession((s) => s.role)
  // Below ~992px the sidebar is always the icon rail so the content keeps its width.
  const narrow = useMediaQuery('(max-width: 62em)')
  const collapsed = useUiState((s) => s.sidebarCollapsed) || narrow
  const location = useLocation()
  const navigate = useNavigate()

  return (
    <AppShell header={{ height: 56 }} navbar={{ width: collapsed ? COLLAPSED : EXPANDED, breakpoint: 0 }} padding="md">
      <AppShell.Header>
        <TopBar />
      </AppShell.Header>
      <AppShell.Navbar p="xs">
        {visibleNav(role).map((item) => {
          const active = item.path === '/' ? location.pathname === '/' : location.pathname.startsWith(item.path)
          const label = t(item.labelKey)
          return (
            <Tooltip key={item.path} label={label} position="right" disabled={!collapsed}>
              <NavLink
                active={active}
                label={collapsed ? undefined : label}
                leftSection={<item.icon size={18} />}
                onClick={() => void navigate(item.path)}
                aria-label={label}
                style={{ borderRadius: 'var(--mantine-radius-sm)' }}
              />
            </Tooltip>
          )
        })}
      </AppShell.Navbar>
      <AppShell.Main>
        <Outlet />
      </AppShell.Main>
    </AppShell>
  )
}
