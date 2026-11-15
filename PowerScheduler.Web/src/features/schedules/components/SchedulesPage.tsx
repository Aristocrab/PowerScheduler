import { Group, Stack, Text } from '@mantine/core'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import type { Schedule, ScheduleStatus } from '@/shared/api/types'
import { formatDateTime } from '@/shared/time'
import { DataTable } from '@/shared/ui/DataTable'
import { PageHeader } from '@/shared/ui/PageHeader'
import { usePageParam } from '@/shared/ui/paging'
import { RegionSelect } from '@/shared/ui/RegionSelect'
import { useRegionNames } from '@/shared/ui/regions'
import { StatusText } from '@/shared/ui/StatusText'
import { useScheduleList } from '../api'

export function StatusBadge({ status }: { status: ScheduleStatus }) {
  const { t } = useTranslation()
  return <StatusText color={status === 'Published' ? 'green' : 'gray'}>{t(`schedules.status.${status}`)}</StatusText>
}

export function SchedulesPage() {
  const { t, i18n } = useTranslation()
  const regionName = useRegionNames()
  const [page, setPage] = usePageParam()
  const [regionId, setRegionId] = useState<string | null>(null)
  const list = useScheduleList(page, regionId)

  return (
    <Stack gap="md">
      <PageHeader title={t('nav.schedules')} />
      <Text size="sm" c="dimmed">
        {t('schedules.hint')}
      </Text>
      <Group>
        <RegionSelect
          clearable
          placeholder={t('common.allRegions')}
          value={regionId}
          onChange={(value) => {
            setRegionId(value)
            setPage(1)
          }}
        />
      </Group>
      <DataTable
        query={list}
        page={page}
        onPageChange={setPage}
        rowKey={(s: Schedule) => s.id}
        columns={[
          { header: t('common.region'), cell: (s) => <Link to={`/schedules/${s.id}`}>{regionName(s.regionId)}</Link> },
          {
            header: t('schedules.period'),
            cell: (s) => `${formatDateTime(s.startsAt, i18n.language)} — ${formatDateTime(s.endsAt, i18n.language)}`,
          },
          { header: t('common.status'), cell: (s) => <StatusBadge status={s.status} /> },
        ]}
      />
    </Stack>
  )
}
