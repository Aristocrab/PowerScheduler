import { Alert, Card, Grid, Group, Stack, Text, Title } from '@mantine/core'
import { useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import { useSearchParams } from 'react-router'
import type { RegionMap } from '@/shared/api/types'
import { QueryState } from '@/shared/ui/QueryState'
import { useOverview, useRegionMaps } from '../api/queries'
import { joinRegions } from '../regionCode'
import { SHAPES } from '../shapes'
import { RegionDrawer } from './RegionDrawer'
import { TopRegionsChart } from './TopRegionsChart'
import { UkraineMap } from './UkraineMap'

export function DashboardPage() {
  const { t } = useTranslation()
  const [params, setParams] = useSearchParams()
  const overview = useOverview()
  const regions = useRegionMaps()
  const selectedId = params.get('region')

  const select = (id: string | null) => {
    const next = new URLSearchParams(params)
    if (id) next.set('region', id)
    else next.delete('region')
    setParams(next, { replace: true })
  }

  return (
    <Stack gap="lg">
      <Title order={2}>
        {t('dashboard.title')}
      </Title>
      <Grid gap="lg">
        <Grid.Col span={{ base: 12, lg: 8 }}>
          <Card withBorder p="md">
            <QueryState query={regions}>
              {(items) =>
                items.length === 0 ? (
                  <Text c="dimmed" ta="center" py="xl">
                    {t('dashboard.noRegions')}
                  </Text>
                ) : (
                  <MapSection items={items} selectedId={selectedId} onSelect={select} />
                )
              }
            </QueryState>
          </Card>
        </Grid.Col>
        <Grid.Col span={{ base: 12, lg: 4 }}>
          <Stack gap="lg">
            <QueryState query={overview}>
              {(data) => (
                <Group grow gap="sm" align="stretch">
                  <Kpi label={t('dashboard.queuesWithoutPower')} value={data.queuesWithoutPowerNow} accent />
                  <Kpi label={t('topbar.publishedSchedules')} value={data.publishedScheduleCount} />
                  <Kpi label={t('dashboard.regions')} value={data.regionCount} />
                  <Kpi label={t('dashboard.queues')} value={data.consumerQueueCount} />
                </Group>
              )}
            </QueryState>
            <Card withBorder p="md">
              <Text className="ps-heading" mb="xs">
                {t('dashboard.topRegions')}
              </Text>
              <QueryState query={regions}>{(items) => <TopRegionsChart regions={items} />}</QueryState>
            </Card>
          </Stack>
        </Grid.Col>
      </Grid>
    </Stack>
  )
}

function MapSection({
  items,
  selectedId,
  onSelect,
}: {
  items: RegionMap[]
  selectedId: string | null
  onSelect: (id: string | null) => void
}) {
  const { t } = useTranslation()
  const selected = items.find((r) => r.regionId === selectedId) ?? null
  const unmatched = useMemo(() => joinRegions(items, SHAPES).unmatched, [items])

  return (
    <>
      <UkraineMap regions={items} selectedId={selectedId} onSelect={onSelect} />
      {unmatched.length > 0 && (
        <Alert mt="sm" color="yellow" variant="light" title={t('dashboard.unmatched')}>
          {unmatched.map((r) => `${r.name} (${r.code})`).join(', ')}
        </Alert>
      )}
      <RegionDrawer region={selected} onClose={() => onSelect(null)} />
    </>
  )
}

function Kpi({ label, value, accent = false }: { label: string; value: number; accent?: boolean }) {
  return (
    // The cards share one row height; the number is pinned to the bottom so the numbers line up
    // whatever the length of the label above them.
    <Card withBorder p="md" miw={120} style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 8 }}>
      <Text size="xs" c="dimmed">
        {label}
      </Text>
      <Text className="ps-kpi-value" c={accent && value > 0 ? 'azure' : undefined}>
        {value}
      </Text>
    </Card>
  )
}
