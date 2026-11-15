import { Alert, Button, Group, Stack, Text } from '@mantine/core'
import { notifications } from '@mantine/notifications'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { api } from '@/shared/api/http'
import type { Schedule, ScheduleStatus, Settings } from '@/shared/api/types'
import { formatDateTime } from '@/shared/time'
import { DataTable } from '@/shared/ui/DataTable'
import { notifyError } from '@/shared/ui/mutations'
import { PageHeader } from '@/shared/ui/PageHeader'
import { usePageParam } from '@/shared/ui/paging'
import { RegionSelect } from '@/shared/ui/RegionSelect'
import { useRegionNames } from '@/shared/ui/regions'
import { StatusText } from '@/shared/ui/StatusText'
import { useGenerateSchedules, useScheduleList } from '../api'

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
  const generate = useGenerateSchedules()
  const settings = useQuery({ queryKey: ['settings'], queryFn: () => api.get<Settings>('/api/Settings') })

  const runGeneration = () =>
    generate.mutate(undefined, {
      onSuccess: ({ queuedRuns }) =>
        notifications.show({
          color: queuedRuns > 0 ? 'green' : 'gray',
          message: queuedRuns > 0 ? t('schedules.generateQueued', { count: queuedRuns }) : t('schedules.generateNothing'),
        }),
      onError: notifyError,
    })

  return (
    <Stack gap="md">
      <PageHeader
        title={t('nav.schedules')}
        actions={
          <Button loading={generate.isPending} onClick={runGeneration}>
            {t('schedules.generate')}
          </Button>
        }
      />
      <Text size="sm" c="dimmed">
        {t('schedules.hint')}
      </Text>
      {settings.data && !settings.data.autoGenerationEnabled && (
        <Alert color="yellow" title={t('schedules.autoOffTitle')}>
          {t('schedules.autoOff')}
        </Alert>
      )}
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
