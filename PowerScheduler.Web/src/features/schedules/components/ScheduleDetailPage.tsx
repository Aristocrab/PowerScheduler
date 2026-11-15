import { Anchor, Card, Stack, Table, Text } from '@mantine/core'
import { useTranslation } from 'react-i18next'
import { Link, useParams } from 'react-router'
import { useQueues } from '@/features/regions/api'
import type { ScheduleDetails } from '@/shared/api/types'
import { formatDateTime } from '@/shared/time'
import { PageHeader } from '@/shared/ui/PageHeader'
import { QueryState } from '@/shared/ui/QueryState'
import { useRegionNames } from '@/shared/ui/regions'
import { useSchedule } from '../api'
import { queueLabel } from '../queueLabel'
import { StatusBadge } from './SchedulesPage'

export function ScheduleDetailPage() {
  const { id = '' } = useParams()
  const schedule = useSchedule(id)
  return <QueryState query={schedule}>{(data) => <Details schedule={data} />}</QueryState>
}

function Details({ schedule }: { schedule: ScheduleDetails }) {
  const { t, i18n } = useTranslation()
  const regionName = useRegionNames()
  const queues = useQueues(schedule.regionId)
  const queueById = new Map((queues.data ?? []).map((q) => [q.id, q]))
  const slots = [...schedule.slots].sort((a, b) => a.startsAt.localeCompare(b.startsAt))

  return (
    <Stack gap="md">
      <Anchor component={Link} to="/schedules" size="sm">
        ← {t('nav.schedules')}
      </Anchor>
      <PageHeader title={regionName(schedule.regionId)} actions={<StatusBadge status={schedule.status} />} />
      <Text c="dimmed" size="sm">
        {formatDateTime(schedule.startsAt, i18n.language)} — {formatDateTime(schedule.endsAt, i18n.language)}
      </Text>

      <Card>
        <Text className="ps-heading" mb="xs">
          {t('schedules.slots')}
        </Text>
        {slots.length === 0 ? (
          <Text c="dimmed" size="sm">
            {t('schedules.noOutages')}
          </Text>
        ) : (
          <Table.ScrollContainer minWidth={500}>
            <Table withRowBorders={false} verticalSpacing="xs">
              <Table.Thead>
                <Table.Tr>
                  <Table.Th>{t('schedules.queue')}</Table.Th>
                  <Table.Th>{t('common.from')}</Table.Th>
                  <Table.Th>{t('common.to')}</Table.Th>
                  <Table.Th>{t('regions.load')}</Table.Th>
                </Table.Tr>
              </Table.Thead>
              <Table.Tbody>
                {slots.map((slot) => {
                  const queue = queueById.get(slot.queueId)
                  return (
                    <Table.Tr key={slot.id}>
                      <Table.Td>{queue ? queueLabel(queue) : '—'}</Table.Td>
                      <Table.Td>{formatDateTime(slot.startsAt, i18n.language)}</Table.Td>
                      <Table.Td>{formatDateTime(slot.endsAt, i18n.language)}</Table.Td>
                      <Table.Td>
                        <span className="ps-mono">
                          {Number(slot.loadMw).toFixed(1)} {t('common.mw')}
                        </span>
                      </Table.Td>
                    </Table.Tr>
                  )
                })}
              </Table.Tbody>
            </Table>
          </Table.ScrollContainer>
        )}
      </Card>
    </Stack>
  )
}
