import { AppShell, NavLink } from '@mantine/core'
import { useTranslation } from 'react-i18next'
import { Outlet, useLocation, useNavigate } from 'react-router'
import { useSession } from '@/shared/auth/session'
import { ChatWidget } from '@/features/chat/ChatWidget'
import { visibleNav } from './nav'
import { TopBar } from './TopBar'

const SIDEBAR_WIDTH = 220

export function Shell() {
  const { t } = useTranslation()
  const role = useSession((s) => s.role)
  const location = useLocation()
  const navigate = useNavigate()

  return (
    <AppShell header={{ height: 56 }} navbar={{ width: SIDEBAR_WIDTH, breakpoint: 0 }} padding="md">
      <AppShell.Header>
        <TopBar />
      </AppShell.Header>
      <AppShell.Navbar p="xs">
        {visibleNav(role).map((item) => {
          const active = item.path === '/' ? location.pathname === '/' : location.pathname.startsWith(item.path)
          return (
            <NavLink
              key={item.path}
              active={active}
              label={t(item.labelKey)}
              onClick={() => void navigate(item.path)}
              styles={{ label: { fontWeight: 500 } }}
            />
          )
        })}
      </AppShell.Navbar>
      <AppShell.Main>
        <Outlet />
      </AppShell.Main>
      <ChatWidget />
    </AppShell>
  )
}
