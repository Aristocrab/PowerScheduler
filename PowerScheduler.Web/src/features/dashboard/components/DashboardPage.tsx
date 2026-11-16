import { Alert, Card, Group, Stack, Text, Title } from '@mantine/core'
import { useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useRegionLabel } from '@/shared/i18n/regionName'
import { useSearchParams } from 'react-router'
import { localName } from '@/shared/i18n/localName'
import { useHiddenWidgets } from '@/features/widgets/hiddenWidgets'
import { useWidgetList } from '@/features/widgets/api'
import { PluginWidgetCard } from '@/features/widgets/PluginWidgetCard'
import { KpiCard } from './KpiCard'
import { SmallWidgetCard } from '@/features/widgets/SmallWidgetCard'
import { WidgetPickerButton, WidgetPickerPanel, type PickerItem } from '@/features/widgets/WidgetPicker'
import type { RegionMap } from '@/shared/api/types'
import { QueryState } from '@/shared/ui/QueryState'
import { useOverview, useRegionMaps } from '../api/queries'
import { joinRegions } from '../regionCode'
import { SHAPES } from '../shapes'
import { RegionDrawer } from './RegionDrawer'
import { TopRegionsChart } from './TopRegionsChart'
import { UkraineMap } from './UkraineMap'

/** The widgets that ship with the site; they are switched on and off like the ones plugins add. */
const KPI_KEYS = ['builtin:kpi-without-power', 'builtin:kpi-regions', 'builtin:kpi-queues'] as const
const BUILT_IN = ['builtin:map', ...KPI_KEYS, 'builtin:top-regions'] as const

export function DashboardPage() {
  const { t, i18n } = useTranslation()
  const [params, setParams] = useSearchParams()
  const overview = useOverview()
  const regions = useRegionMaps()
  const pluginWidgets = useWidgetList()
  const hidden = useHiddenWidgets((state) => state.hidden)
  const [pickerOpened, setPickerOpened] = useState(false)
  const selectedId = params.get('region')

  const select = (id: string | null) => {
    const next = new URLSearchParams(params)
    if (id) next.set('region', id)
    else next.delete('region')
    setParams(next, { replace: true })
  }

  const shown = (key: string) => !hidden.includes(key)
  const plugin = pluginWidgets.data ?? []
  const pickerItems: PickerItem[] = [
    { key: 'builtin:map', label: t('widgets.map') },
    { key: 'builtin:kpi-without-power', label: t('dashboard.queuesWithoutPower') },
    { key: 'builtin:kpi-regions', label: t('dashboard.regions') },
    { key: 'builtin:kpi-queues', label: t('dashboard.queues') },
    { key: 'builtin:top-regions', label: t('dashboard.topRegions') },
    ...plugin.map((widget) => ({
      key: widget.key,
      label: localName(widget.title, i18n.language),
      source: localName(widget.pluginName, i18n.language),
    })),
  ]
  const visiblePlugin = plugin.filter((widget) => shown(widget.key))
  // small plugin widgets sit in the row of key figures; the others are blocks of their own
  const smallPlugin = visiblePlugin.filter((widget) => widget.size === 'small')
  const blockPlugin = visiblePlugin.filter((widget) => widget.size !== 'small')
  const kpiCount = KPI_KEYS.filter(shown).length + smallPlugin.length
  const anyKpi = kpiCount > 0
  const nothingShown = BUILT_IN.every((key) => !shown(key)) && visiblePlugin.length === 0

  return (
    <Stack gap="lg">
      <Group justify="space-between" gap="xs">
        <Title order={2}>{t('dashboard.title')}</Title>
        <WidgetPickerButton opened={pickerOpened} onToggle={() => setPickerOpened((current) => !current)} />
      </Group>
      <WidgetPickerPanel items={pickerItems} opened={pickerOpened} />

      {nothingShown && (
        <Text c="dimmed" size="sm">
          {t('widgets.allHidden')}
        </Text>
      )}

      <div className="ps-dash">
        {shown('builtin:map') && (
          // the map spans the rows of the two widgets next to it, when both are there
          <div className="ps-dash-item" data-size="map" data-rows={anyKpi && shown('builtin:top-regions') ? 2 : 1}>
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
          </div>
        )}

        {anyKpi && (
          <div className="ps-dash-item" data-size="kpi">
            <QueryState query={overview}>
              {(data) => (
                // up to three across on a phone, then two by two; as many as fit on a wide screen
                <div className="ps-kpis" style={{ ['--kpi-cols' as string]: kpiCount <= 3 ? kpiCount : 2 }}>
                  {shown('builtin:kpi-without-power') && (
                    <KpiCard
                      label={t('dashboard.queuesWithoutPower')}
                      value={data.queuesWithoutPowerNow}
                      colour={data.queuesWithoutPowerNow > 0 ? 'azure' : undefined}
                    />
                  )}
                  {shown('builtin:kpi-regions') && <KpiCard label={t('dashboard.regions')} value={data.regionCount} />}
                  {shown('builtin:kpi-queues') && <KpiCard label={t('dashboard.queues')} value={data.consumerQueueCount} />}
                  {smallPlugin.map((widget) => (
                    <SmallWidgetCard key={widget.key} widget={widget} />
                  ))}
                </div>
              )}
            </QueryState>
          </div>
        )}

        {shown('builtin:top-regions') && (
          <div className="ps-dash-item" data-size="chart">
            <Card withBorder p="md">
              <Text className="ps-heading" mb="xs">
                {t('dashboard.topRegions')}
              </Text>
              <QueryState query={regions}>{(items) => <TopRegionsChart regions={items} />}</QueryState>
            </Card>
          </div>
        )}

        {blockPlugin.map((widget) => (
          <div key={widget.key} className="ps-dash-item" data-size={widget.size}>
            <PluginWidgetCard widget={widget} />
          </div>
        ))}
      </div>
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
  const label = useRegionLabel()
  const selected = items.find((r) => r.regionId === selectedId) ?? null
  const unmatched = useMemo(() => joinRegions(items, SHAPES).unmatched, [items])

  return (
    <>
      <UkraineMap regions={items} selectedId={selectedId} onSelect={onSelect} />
      {unmatched.length > 0 && (
        <Alert mt="sm" color="yellow" variant="light" title={t('dashboard.unmatched')}>
          {unmatched.map((r) => `${label(r)} (${r.code})`).join(', ')}
        </Alert>
      )}
      <RegionDrawer region={selected} onClose={() => onSelect(null)} />
    </>
  )
}
