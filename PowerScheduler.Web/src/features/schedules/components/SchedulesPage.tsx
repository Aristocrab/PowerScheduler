import { Alert, Button, Card, SimpleGrid, Stack, Text, UnstyledButton } from '@mantine/core'
import { notifications } from '@mantine/notifications'
import { useQuery } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { useRegionLabel } from '@/shared/i18n/regionName'
import { Link } from 'react-router'
import { useRegionMaps } from '@/features/dashboard/api/queries'
import { regionColour } from '@/features/dashboard/colour'
import { api } from '@/shared/api/http'
import type { Settings } from '@/shared/api/types'
import { QueryState } from '@/shared/ui/QueryState'
import { notifyError } from '@/shared/ui/mutations'
import { PageHeader } from '@/shared/ui/PageHeader'
import { useRegions } from '@/shared/ui/regions'
import { useGenerateSchedules } from '../api'

/** Every region as a card; a click opens that region's schedule for a day. */
export function SchedulesPage() {
  const { t } = useTranslation()
  const label = useRegionLabel()
  const regions = useRegions()
  const maps = useRegionMaps()
  const generate = useGenerateSchedules()
  const settings = useQuery({ queryKey: ['settings'], queryFn: () => api.get<Settings>('/api/Settings') })

  const status = new Map((maps.data ?? []).map((m) => [m.regionId, m]))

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
      <QueryState query={regions}>
        {(items) => (
          <SimpleGrid cols={{ base: 1, xs: 2, md: 3, xl: 4 }} spacing="sm">
            {items.map((region) => {
              const map = status.get(region.id)
              const total = map?.sectors.reduce((sum, s) => sum + s.queues.length, 0) ?? 0
              const off = map?.queuesWithoutPowerNow ?? 0
              return (
                <UnstyledButton key={region.id} component={Link} to={`/schedules/${region.id}`}>
                  <Card className="ps-region-card">
                    <Text fw={600}>{label(region)}</Text>
                    <Text size="sm" c="dimmed" mt={4}>
                      <span
                        className="ps-dot"
                        style={{ background: total === 0 ? '#555' : regionColour(off / total) }}
                      />
                      {total === 0 ? t('schedules.noQueues') : t('schedules.queuesOffNow', { off, total })}
                    </Text>
                  </Card>
                </UnstyledButton>
              )
            })}
          </SimpleGrid>
        )}
      </QueryState>
    </Stack>
  )
}
