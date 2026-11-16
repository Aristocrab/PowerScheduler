import {
  Burger,
  Button,
  Divider,
  Group,
  Menu,
  SegmentedControl,
  Text,
} from '@mantine/core'
import { DateTime } from 'luxon'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { useOverview, useRegionMaps } from '@/features/dashboard/api/queries'
import { outageLoadMw } from '@/features/dashboard/regionCode'
import { useSession } from '@/shared/auth/session'
import { type Locale, setLocale } from '@/shared/i18n'
import { ZONE } from '@/shared/time'

function useNow(): number {
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    const id = window.setInterval(() => setNow(Date.now()), 1000)
    return () => window.clearInterval(id)
  }, [])
  return now
}

/** `width` reserves room (in `ch`) for the value so changing numbers never shift neighbours. */
function Metric({ label, value, tone, width }: { label: string; value: string; tone?: 'alert'; width: number }) {
  return (
    <Group gap={6} wrap="nowrap" visibleFrom="md">
      <Text size="xs" c="dimmed">
        {label}
      </Text>
      <Text size="sm" fw={500} className="ps-mono" miw={`${width}ch`} c={tone === 'alert' ? 'azure' : undefined}>
        {value}
      </Text>
    </Group>
  )
}

export function TopBar({ navOpened, onToggleNav }: { navOpened: boolean; onToggleNav: () => void }) {
  const { t } = useTranslation()
  const now = useNow()
  const overview = useOverview()
  const regions = useRegionMaps()

  const outage = (regions.data ?? []).reduce((sum, r) => sum + outageLoadMw(r), 0)
  const withoutPower = overview.data?.queuesWithoutPowerNow
  const totalQueues = overview.data?.consumerQueueCount
  const secondsAgo = overview.dataUpdatedAt ? Math.min(99, Math.max(0, Math.round((now - overview.dataUpdatedAt) / 1000))) : null
  const clock = DateTime.fromMillis(now, { zone: ZONE }).toFormat('HH:mm:ss')

  return (
    <Group h="100%" px={{ base: 'xs', sm: 'md' }} justify="space-between" wrap="nowrap">
      <Group gap="sm" wrap="nowrap">
        <Burger opened={navOpened} onClick={onToggleNav} hiddenFrom="sm" size="sm" aria-label="Menu" />
        <Link to="/" style={{ textDecoration: 'none', color: 'inherit' }}>
          <Group gap={6} wrap="nowrap">
            <span className="ps-wordmark">
              Power<span className="ps-wordmark-dot">•</span>Scheduler
            </span>
          </Group>
        </Link>
      </Group>

      <Group gap="xl" wrap="nowrap" visibleFrom="md">
        <Metric label={t('topbar.withoutPower')} value={withoutPower === undefined || totalQueues === undefined ? '—' : `${withoutPower}/${totalQueues}`} tone={withoutPower ? 'alert' : undefined} width={8} />
        <Metric label={t('topbar.outageLoad')} value={regions.data ? `${outage.toFixed(1)} ${t('common.mw')}` : '—'} width={12} />
      </Group>

      <Group gap="sm" wrap="nowrap">
        <Group gap={6} wrap="nowrap" visibleFrom="sm">
          <Text fw={500} className="ps-mono">
            {clock}
          </Text>
          {/* Fixed width + tabular digits: the label never changes size as the seconds tick. */}
          <Text size="xs" c="dimmed" w={150} style={{ fontVariantNumeric: 'tabular-nums', whiteSpace: 'nowrap' }}>
            {secondsAgo === null ? '' : t('topbar.updated', { seconds: secondsAgo })}
          </Text>
        </Group>

        <Group gap="sm" wrap="nowrap" visibleFrom="sm">
          <AccountControls />
        </Group>
      </Group>
    </Group>
  )
}

/** Language switch and the user menu (or the login button): in the top bar on wide screens, in the sidebar on phones. */
export function AccountControls({ stacked = false }: { stacked?: boolean }) {
  const { t, i18n } = useTranslation()
  const { username, role, clear } = useSession()

  const language = (
    <SegmentedControl
      size={stacked ? 'sm' : 'xs'}
      value={i18n.language}
      onChange={(value) => setLocale(value as Locale)}
      data={[
        { value: 'uk', label: 'UK' },
        { value: 'en', label: 'EN' },
      ]}
    />
  )

  // In the sidebar there is no menu to open: the name and the logout button are right there.
  if (stacked) {
    return (
      <>
        <Divider />
        <Group>{language}</Group>
        {username && role ? (
          <Group justify="space-between" wrap="nowrap" className="ps-account">
            <div style={{ minWidth: 0 }}>
              <Text size="sm" fw={600} truncate>
                {username}
              </Text>
              <Text size="xs" c="dimmed">
                {t(`topbar.role.${role}`)}
              </Text>
            </div>
            <Button variant="default" size="xs" onClick={clear}>
              {t('topbar.logout')}
            </Button>
          </Group>
        ) : (
          <Button component={Link} to="/login" size="sm" w="fit-content">
            {t('topbar.login')}
          </Button>
        )}
      </>
    )
  }

  return (
    <>
      {language}
      {username && role ? (
        <Menu position="bottom-end">
          <Menu.Target>
            <Button variant="default" size="xs">
              {username}
            </Button>
          </Menu.Target>
          <Menu.Dropdown>
            <Menu.Label>{t(`topbar.role.${role}`)}</Menu.Label>
            <Menu.Item onClick={clear}>{t('topbar.logout')}</Menu.Item>
          </Menu.Dropdown>
        </Menu>
      ) : (
        <Button component={Link} to="/login" size="xs">
          {t('topbar.login')}
        </Button>
      )}
    </>
  )
}
