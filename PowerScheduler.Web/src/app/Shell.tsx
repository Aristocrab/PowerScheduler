import { AppShell, NavLink, Stack } from '@mantine/core'
import { useDisclosure } from '@mantine/hooks'
import { useTranslation } from 'react-i18next'
import { Suspense, lazy, useEffect, useState } from 'react'
import { Link, Outlet, useLocation } from 'react-router'
import { useSession } from '@/shared/auth/session'
import { visibleNav } from './nav'
import { PageScrollbar } from './PageScrollbar'
import { AccountControls, TopBar } from './TopBar'

// The chat (with its Markdown renderer) is the heaviest part and is not needed to show the first page.
const ChatWidget = lazy(async () => ({ default: (await import('@/features/chat/ChatWidget')).ChatWidget }))

const SIDEBAR_WIDTH = 220

export function Shell() {
  const { t } = useTranslation()
  const role = useSession((s) => s.role)
  const location = useLocation()
  const [main, setMain] = useState<HTMLElement | null>(null)
  const [navOpened, { toggle: toggleNav, close: closeNav }] = useDisclosure(false)

  // Sets the browser tab title to "Page name / PowerScheduler" for each route.
  useEffect(() => {
    const titleKeyByPath: Record<string, string> = {
      '/': 'pageTitles.dashboard',
      '/schedules': 'pageTitles.schedules',
      '/calculations': 'pageTitles.calculations',
      '/factors': 'pageTitles.factors',
      '/algorithms': 'pageTitles.algorithms',
      '/capacity': 'pageTitles.capacity',
      '/regions': 'pageTitles.regions',
      '/plugins': 'pageTitles.plugins',
      '/users': 'pageTitles.users',
      '/settings': 'pageTitles.settings',
      '/login': 'pageTitles.login',
    }
    // Detail routes fall back to their list page title.
    const key =
      titleKeyByPath[location.pathname] ??
      (location.pathname.startsWith('/schedules/') ? 'pageTitles.schedules' : null) ??
      (location.pathname.startsWith('/regions/') ? 'pageTitles.regions' : null) ??
      'pageTitles.dashboard'
    document.title = `${t(key)} / PowerScheduler`
    closeNav()
  }, [location.pathname, t, closeNav])

  return (
    <AppShell header={{ height: 56 }} navbar={{ width: SIDEBAR_WIDTH, breakpoint: 'sm', collapsed: { mobile: !navOpened } }} padding={{ base: 'xs', sm: 'md' }}>
      <AppShell.Header>
        <TopBar navOpened={navOpened} onToggleNav={toggleNav} />
      </AppShell.Header>
      <AppShell.Navbar p="xs">
        {visibleNav(role).map((item) => {
          const active = item.path === '/' ? location.pathname === '/' : location.pathname.startsWith(item.path)
          return (
            <NavLink
              key={item.path}
              active={active}
              label={t(item.labelKey)}
              component={Link}
              to={item.path}
              styles={{ label: { fontWeight: 500 } }}
            />
          )
        })}
        <Stack gap="sm" mt={32} hiddenFrom="sm">
          <AccountControls stacked />
        </Stack>
      </AppShell.Navbar>
      <AppShell.Main pb={{ base: 88, sm: undefined }} ref={setMain}>
        <Outlet />
      </AppShell.Main>
      <PageScrollbar target={main} />
      <Suspense fallback={null}>
        <ChatWidget />
      </Suspense>
    </AppShell>
  )
}
