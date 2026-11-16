import { Drawer, Group, Progress, Stack, Text } from '@mantine/core'
import { useTranslation } from 'react-i18next'
import { useRegionLabel } from '@/shared/i18n/regionName'
import type { RegionMap } from '@/shared/api/types'
import { formatTime } from '@/shared/time'
import { StatusText } from '@/shared/ui/StatusText'
import { outageLoadMw, totalQueues } from '../regionCode'

interface Props {
  region: RegionMap | null
  onClose: () => void
}

export function RegionDrawer({ region, onClose }: Props) {
  const { t, i18n } = useTranslation()
  const label = useRegionLabel()

  return (
    <Drawer opened={region !== null} onClose={onClose} position="right" size="lg" title={region ? label(region) : undefined}>
      {region && (
        <Stack gap="lg">
          <Group gap="xl">
            <Stat label={t('dashboard.queuesWithoutPower')} value={`${region.queuesWithoutPowerNow} / ${totalQueues(region)}`} />
            <Stat label={t('dashboard.outageLoadMw')} value={outageLoadMw(region).toFixed(1)} />
            <Stat label={t('dashboard.sectors')} value={String(region.sectors.length)} />
          </Group>

          {region.sectors.map((sector) => {
            const percent = sector.capacityMw > 0 ? (Number(sector.outageLoadMw) / Number(sector.capacityMw)) * 100 : 0
            return (
              <Stack key={sector.id} gap="xs">
                <Group justify="space-between">
                  <Text className="ps-heading">{sector.name}</Text>
                  <Text size="sm" c="dimmed" className="ps-mono">
                    {t('dashboard.drawer.outageLoad')} {Number(sector.outageLoadMw).toFixed(1)} / {Number(sector.capacityMw).toFixed(1)} {t('common.mw')}
                  </Text>
                </Group>
                <Progress value={percent} color="azure" size="xs" />
                <Stack gap={6}>
                  {sector.queues.map((queue) => (
                    <div key={queue.queueId} className="ps-pill">
                      <Text size="sm" c="dimmed" className="ps-mono" w={34}>
                        #{queue.number}
                      </Text>
                      <Text size="sm" flex={1}>
                        {queue.name}
                      </Text>
                      <Text size="xs" c="dimmed">
                        {queue.isOutageNow && queue.currentOutageEndsAt
                          ? t('dashboard.drawer.outageEnds', { time: formatTime(queue.currentOutageEndsAt, i18n.language) })
                          : queue.nextOutageStartsAt
                            ? t('dashboard.drawer.nextOutage', { time: formatTime(queue.nextOutageStartsAt, i18n.language) })
                            : ''}
                      </Text>
                      <StatusText color={queue.isOutageNow ? 'azure' : 'green'}>
                        {queue.isOutageNow ? t('dashboard.drawer.withoutPower') : t('dashboard.drawer.noOutage')}
                      </StatusText>
                      <Text size="sm" className="ps-mono" w={72} ta="right">
                        {Number(queue.loadMw).toFixed(1)} {t('common.mw')}
                      </Text>
                    </div>
                  ))}
                </Stack>
              </Stack>
            )
          })}
        </Stack>
      )}
    </Drawer>
  )
}

function Stat({ label, value }: { label: string; value: string }) {
  return (
    <Stack gap={0}>
      <Text size="xs" c="dimmed">
        {label}
      </Text>
      <Text className="ps-kpi-value" fz="1.9rem">
        {value}
      </Text>
    </Stack>
  )
}
