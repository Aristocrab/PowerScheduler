import { ActionIcon, Anchor, Badge, Button, Card, Group, Stack, Text } from '@mantine/core'
import { IconChevronLeft, IconChevronRight } from '@tabler/icons-react'
import { DateTime } from 'luxon'
import { useTranslation } from 'react-i18next'
import { Link, useParams, useSearchParams } from 'react-router'
import { useQueues } from '@/features/regions/api'
import { ZONE, parseInstant } from '@/shared/time'
import { PageHeader } from '@/shared/ui/PageHeader'
import { QueryState } from '@/shared/ui/QueryState'
import { useRegionNames } from '@/shared/ui/regions'
import { useRegionSchedules, useSchedule } from '../api'
import { OutageTimeline } from './OutageTimeline'

const today = () => DateTime.now().setZone(ZONE).toISODate() ?? ''

/** One region's outage schedule for one day, all queues on one chart; the day is switched with the arrows. */
export function RegionSchedulePage() {
  const { regionId = '' } = useParams()
  const { t, i18n } = useTranslation()
  const regionName = useRegionNames()
  const [params, setParams] = useSearchParams()
  const schedules = useRegionSchedules(regionId)
  const queues = useQueues(regionId)

  const date = params.get('date') ?? today()
  const setDate = (next: string) => {
    const copy = new URLSearchParams(params)
    if (next === today()) copy.delete('date')
    else copy.set('date', next)
    setParams(copy, { replace: true })
  }

  const dayOf = (startsAt: string) => parseInstant(startsAt).toISODate() ?? ''
  const days = (schedules.data ?? []).map((s) => dayOf(s.startsAt)).sort()
  const first = days[0]
  const last = days[days.length - 1]
  const schedule = (schedules.data ?? []).find((s) => dayOf(s.startsAt) === date) ?? null
  const details = useSchedule(schedule?.id ?? null)

  const shift = (delta: number) => {
    const next = DateTime.fromISO(date, { zone: ZONE }).plus({ days: delta }).toISODate()
    if (next) setDate(next)
  }
  const label = DateTime.fromISO(date, { zone: ZONE })
    .setLocale(i18n.language)
    .toLocaleString({ weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' })

  return (
    <Stack gap="md">
      <Anchor component={Link} to="/schedules" size="sm">
        ← {t('nav.schedules')}
      </Anchor>
      <PageHeader title={regionName(regionId)} />

      <Group justify="center" gap="sm" wrap="nowrap">
        <ActionIcon
          variant="default"
          size="lg"
          aria-label={t('schedules.previousDay')}
          disabled={!first || date <= first}
          onClick={() => shift(-1)}
        >
          <IconChevronLeft size={18} />
        </ActionIcon>
        <Stack gap={2} align="center" miw={{ base: 0, sm: 240 }} flex={{ base: 1, sm: 'none' }} ta="center">
          <Text fw={600} tt="capitalize">
            {label}
          </Text>
          {date === today() ? (
            <Badge variant="light">{t('schedules.today')}</Badge>
          ) : (
            <Button variant="subtle" size="compact-xs" onClick={() => setDate(today())}>
              {t('schedules.backToToday')}
            </Button>
          )}
        </Stack>
        <ActionIcon
          variant="default"
          size="lg"
          aria-label={t('schedules.nextDay')}
          disabled={!last || date >= last}
          onClick={() => shift(1)}
        >
          <IconChevronRight size={18} />
        </ActionIcon>
      </Group>

      <QueryState query={schedules}>
        {() =>
          schedule === null ? (
            <Card>
              <Text c="dimmed" size="sm">
                {t('schedules.noSchedule')}
              </Text>
            </Card>
          ) : (
            <QueryState query={details}>
              {(data) => (
                <Card>
                  <OutageTimeline schedule={data} queues={queues.data ?? []} />
                </Card>
              )}
            </QueryState>
          )
        }
      </QueryState>
    </Stack>
  )
}
