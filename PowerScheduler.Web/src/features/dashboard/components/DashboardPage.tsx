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
import type { Overview, RegionMap } from '@/shared/api/types'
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
  // a plugin widget is either small (1x1) or large (3x2); the old half/full sizes count as large
  const smallPlugin = visiblePlugin.filter((widget) => widget.size === 'small')
  const largePlugin = visiblePlugin.filter((widget) => widget.size !== 'small')
  const nothingShown = BUILT_IN.every((key) => !shown(key)) && visiblePlugin.length === 0
  const showMap = shown('builtin:map')

  const kpi = (key: (typeof KPI_KEYS)[number], label: string, pick: (data: Overview) => number, tone?: (value: number) => string | undefined) =>
    shown(key) && (
      <div key={key} className="ps-dash-item" data-size="small">
        <QueryState query={overview}>
          {(data) => <KpiCard label={label} value={pick(data)} colour={tone?.(pick(data))} />}
        </QueryState>
      </div>
    )

  return (
    <Stack gap="xs">
      {/* one block, so the stack's gap does not appear all at once when the panel starts to open */}
      <div>
        <Group justify="space-between" gap="xs">
          <Title order={2}>{t('dashboard.title')}</Title>
          <WidgetPickerButton opened={pickerOpened} onToggle={() => setPickerOpened((current) => !current)} />
        </Group>
        <WidgetPickerPanel items={pickerItems} opened={pickerOpened} />
      </div>

      {nothingShown && (
        <Text c="dimmed" size="sm">
          {t('widgets.allHidden')}
        </Text>
      )}

      {/* map on the left (5 of 8 columns, 4 rows); the widgets on the right: small ones first, then large ones */}
      <div className="ps-dash" data-map={showMap ? 'on' : 'off'}>
        {showMap && (
          <div className="ps-dash-map">
            <Card withBorder p="md" h="100%">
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

        <div className="ps-dash-side">
          {kpi('builtin:kpi-without-power', t('dashboard.queuesWithoutPower'), (d) => d.queuesWithoutPowerNow, (v) => (v > 0 ? 'azure' : undefined))}
          {kpi('builtin:kpi-regions', t('dashboard.regions'), (d) => d.regionCount)}
          {kpi('builtin:kpi-queues', t('dashboard.queues'), (d) => d.consumerQueueCount)}
          {smallPlugin.map((widget) => (
            <div key={widget.key} className="ps-dash-item" data-size="small">
              <SmallWidgetCard widget={widget} />
            </div>
          ))}

          {shown('builtin:top-regions') && (
            <div className="ps-dash-item" data-size="large">
              <Card withBorder p="md">
                <Text className="ps-heading" mb="xs">
                  {t('dashboard.topRegions')}
                </Text>
                <QueryState query={regions}>{(items) => <TopRegionsChart regions={items} />}</QueryState>
              </Card>
            </div>
          )}
          {largePlugin.map((widget) => (
            <div key={widget.key} className="ps-dash-item" data-size="large">
              <PluginWidgetCard widget={widget} />
            </div>
          ))}
        </div>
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
