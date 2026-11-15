import { Badge, Drawer, Group, Progress, Stack, Table, Text } from '@mantine/core'
import { useTranslation } from 'react-i18next'
import type { RegionMap } from '@/shared/api/types'
import { formatTime } from '@/shared/time'
import { outageLoadMw, totalQueues } from '../regionCode'

interface Props {
  region: RegionMap | null
  onClose: () => void
}

export function RegionDrawer({ region, onClose }: Props) {
  const { t, i18n } = useTranslation()

  return (
    <Drawer opened={region !== null} onClose={onClose} position="right" size="lg" title={region?.name}>
      {region && (
        <Stack gap="md">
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
                  <Text fw={600}>{sector.name}</Text>
                  <Text size="sm" c="dimmed">
                    {t('dashboard.drawer.outageLoad')} {Number(sector.outageLoadMw).toFixed(1)} / {Number(sector.capacityMw).toFixed(1)} {t('common.mw')}
                  </Text>
                </Group>
                <Progress value={percent} color={percent > 50 ? 'red' : 'yellow'} size="sm" />
                <Table withRowBorders={false} verticalSpacing={4}>
                  <Table.Tbody>
                    {sector.queues.map((queue) => (
                      <Table.Tr key={queue.queueId}>
                        <Table.Td w={40}>#{queue.number}</Table.Td>
                        <Table.Td>{queue.name}</Table.Td>
                        <Table.Td>
                          <Badge variant="light" color={queue.isOutageNow ? 'red' : 'green'}>
                            {queue.isOutageNow ? t('dashboard.drawer.withoutPower') : t('dashboard.drawer.noOutage')}
                          </Badge>
                        </Table.Td>
                        <Table.Td>
                          <Text size="xs" c="dimmed">
                            {queue.isOutageNow && queue.currentOutageEndsAt
                              ? t('dashboard.drawer.outageEnds', { time: formatTime(queue.currentOutageEndsAt, i18n.language) })
                              : queue.nextOutageStartsAt
                                ? t('dashboard.drawer.nextOutage', { time: formatTime(queue.nextOutageStartsAt, i18n.language) })
                                : ''}
                          </Text>
                        </Table.Td>
                        <Table.Td ta="right">
                          {Number(queue.loadMw).toFixed(1)} {t('common.mw')}
                        </Table.Td>
                      </Table.Tr>
                    ))}
                  </Table.Tbody>
                </Table>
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
      <Text fw={700} size="xl">
        {value}
      </Text>
    </Stack>
  )
}
