import {
  ActionIcon,
  Burger,
  Button,
  Group,
  Menu,
  SegmentedControl,
  Text,
  useComputedColorScheme,
  useMantineColorScheme,
} from '@mantine/core'
import { IconLogout, IconMoon, IconSun, IconUser } from '@tabler/icons-react'
import { DateTime } from 'luxon'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { useOverview, useRegionMaps } from '@/features/dashboard/api/queries'
import { outageLoadMw } from '@/features/dashboard/regionCode'
import { useSession } from '@/shared/auth/session'
import { type Locale, setLocale } from '@/shared/i18n'
import { ZONE } from '@/shared/time'
import { BRAND_ICON } from './nav'
import { useUiState } from './uiState'

function useNow(): number {
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    const id = window.setInterval(() => setNow(Date.now()), 1000)
    return () => window.clearInterval(id)
  }, [])
  return now
}

function Metric({ label, value, tone }: { label: string; value: string; tone?: 'alert' }) {
  return (
    <Group gap={6} wrap="nowrap" visibleFrom="md">
      <Text size="xs" c="dimmed">
        {label}
      </Text>
      <Text size="sm" fw={500} className="ps-mono" c={tone === 'alert' ? 'ember' : undefined}>
        {value}
      </Text>
    </Group>
  )
}

export function TopBar() {
  const { t, i18n } = useTranslation()
  const now = useNow()
  const overview = useOverview()
  const regions = useRegionMaps()
  const { username, role, clear } = useSession()
  const toggleSidebar = useUiState((s) => s.toggleSidebar)
  const collapsed = useUiState((s) => s.sidebarCollapsed)
  const { setColorScheme } = useMantineColorScheme()
  const scheme = useComputedColorScheme('dark')

  const outage = (regions.data ?? []).reduce((sum, r) => sum + outageLoadMw(r), 0)
  const withoutPower = overview.data?.queuesWithoutPowerNow
  const secondsAgo = overview.dataUpdatedAt ? Math.max(0, Math.round((now - overview.dataUpdatedAt) / 1000)) : null
  const clock = DateTime.fromMillis(now, { zone: ZONE }).toFormat('HH:mm:ss')

  return (
    <Group h="100%" px="md" justify="space-between" wrap="nowrap">
      <Group gap="sm" wrap="nowrap">
        <Burger opened={!collapsed} onClick={toggleSidebar} size="sm" visibleFrom="md" aria-label={collapsed ? t('nav.expand') : t('nav.collapse')} />
        <Link to="/" style={{ textDecoration: 'none', color: 'inherit' }}>
          <Group gap={6} wrap="nowrap">
            <BRAND_ICON size={20} color="var(--ember-accent)" />
            <span className="ps-wordmark">
              Power<span className="ps-wordmark-dot">•</span>Scheduler
            </span>
          </Group>
        </Link>
      </Group>

      <Group gap="xl" wrap="nowrap">
        <Metric label={t('topbar.withoutPower')} value={withoutPower === undefined ? '—' : String(withoutPower)} tone={withoutPower ? 'alert' : undefined} />
        <Metric label={t('topbar.outageLoad')} value={regions.data ? `${outage.toFixed(1)} ${t('common.mw')}` : '—'} />
        <Metric label={t('topbar.publishedSchedules')} value={overview.data ? String(overview.data.publishedScheduleCount) : '—'} />
      </Group>

      <Group gap="sm" wrap="nowrap">
        <Group gap={6} wrap="nowrap" visibleFrom="sm">
          <Text fw={500} className="ps-mono">
            {clock}
          </Text>
          {secondsAgo !== null && (
            <Text size="xs" c="dimmed">
              {t('topbar.updated', { seconds: secondsAgo })}
            </Text>
          )}
        </Group>

        <SegmentedControl
          size="xs"
          value={i18n.language}
          onChange={(value) => setLocale(value as Locale)}
          data={[
            { value: 'uk', label: 'UK' },
            { value: 'en', label: 'EN' },
          ]}
        />

        <ActionIcon
          variant="default"
          onClick={() => setColorScheme(scheme === 'dark' ? 'light' : 'dark')}
          aria-label={scheme === 'dark' ? t('topbar.lightMode') : t('topbar.darkMode')}
        >
          {scheme === 'dark' ? <IconSun size={16} /> : <IconMoon size={16} />}
        </ActionIcon>

        {username && role ? (
          <Menu position="bottom-end">
            <Menu.Target>
              <Button variant="default" size="xs" leftSection={<IconUser size={14} />}>
                {username}
              </Button>
            </Menu.Target>
            <Menu.Dropdown>
              <Menu.Label>{t(`topbar.role.${role}`)}</Menu.Label>
              <Menu.Item leftSection={<IconLogout size={14} />} onClick={clear}>
                {t('topbar.logout')}
              </Menu.Item>
            </Menu.Dropdown>
          </Menu>
        ) : (
          <Button component={Link} to="/login" size="xs">
            {t('topbar.login')}
          </Button>
        )}
      </Group>
    </Group>
  )
}
