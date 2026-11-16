import { ActionIcon, Anchor, Button, Card, Group, Stack, Table, Text } from '@mantine/core'
import { IconEdit, IconTrash } from '@tabler/icons-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useRegionLabel } from '@/shared/i18n/regionName'
import { Link, useParams } from 'react-router'
import type { ConsumerQueue, GridSector } from '@/shared/api/types'
import { confirmDelete } from '@/shared/ui/mutations'
import { PageHeader } from '@/shared/ui/PageHeader'
import { QueryState } from '@/shared/ui/QueryState'
import { useDeleteQueue, useDeleteSector, useQueues, useRegionDetails } from '../api'
import { QueueFormModal, SectorFormModal } from './SectorQueueModals'

type SectorForm = { sector?: GridSector } | undefined
type QueueForm = { sectorId: string; queue?: ConsumerQueue } | undefined

export function RegionDetailPage() {
  const { t } = useTranslation()
  const label = useRegionLabel()
  const { id = '' } = useParams()
  const region = useRegionDetails(id)
  const queues = useQueues(id)
  const removeSector = useDeleteSector()
  const removeQueue = useDeleteQueue()
  const [sectorForm, setSectorForm] = useState<SectorForm>()
  const [queueForm, setQueueForm] = useState<QueueForm>()

  const allQueues = queues.data ?? []
  const nextNumber = allQueues.reduce((max, q) => Math.max(max, q.number), 0) + 1

  return (
    <QueryState query={region}>
      {(data) => (
        <>
          <Anchor component={Link} to="/regions" size="sm">
            ← {t('nav.regions')}
          </Anchor>
          <PageHeader
            title={`${label(data)} (${data.code})`}
            actions={
              <Button onClick={() => setSectorForm({})}>
                {t('regions.addSector')}
              </Button>
            }
          />
          <Stack>
            {data.gridSectors.map((sector) => {
              const sectorQueues = allQueues.filter((q) => q.gridSectorId === sector.id)
              return (
                <Card key={sector.id} withBorder>
                  <Group justify="space-between" mb="xs">
                    <Group gap="sm">
                      <Text className="ps-heading">{sector.name}</Text>
                      <Text size="sm" c="dimmed" className="ps-mono">
                        {Number(sector.capacityMw).toFixed(1)} {t('common.mw')}
                      </Text>
                    </Group>
                    <Group gap={4}>
                      <Button size="xs" variant="light" onClick={() => setQueueForm({ sectorId: sector.id })}>
                        {t('regions.addQueue')}
                      </Button>
                      <ActionIcon variant="subtle" aria-label={t('common.edit')} onClick={() => setSectorForm({ sector })}>
                        <IconEdit size={16} />
                      </ActionIcon>
                      <ActionIcon
                        variant="subtle"
                        color="red"
                        aria-label={t('common.delete')}
                        onClick={() => confirmDelete(() => removeSector.mutateAsync(sector.id))}
                      >
                        <IconTrash size={16} />
                      </ActionIcon>
                    </Group>
                  </Group>
                  {sectorQueues.length === 0 ? (
                    <Text size="sm" c="dimmed">
                      {t('common.empty')}
                    </Text>
                  ) : (
                    <Table withRowBorders={false} verticalSpacing="xs">
                      <Table.Tbody>
                        {sectorQueues.map((queue) => (
                          <Table.Tr key={queue.id}>
                            <Table.Td w={50}>#{queue.number}</Table.Td>
                            <Table.Td>{queue.name}</Table.Td>
                            <Table.Td>{t(`priority.${queue.priority}`)}</Table.Td>
                            <Table.Td>
                              {Number(queue.loadMw).toFixed(1)} {t('common.mw')}
                            </Table.Td>
                            <Table.Td w={90}>
                              <Group gap={4} wrap="nowrap">
                                <ActionIcon variant="subtle" aria-label={t('common.edit')} onClick={() => setQueueForm({ sectorId: sector.id, queue })}>
                                  <IconEdit size={16} />
                                </ActionIcon>
                                <ActionIcon
                                  variant="subtle"
                                  color="red"
                                  aria-label={t('common.delete')}
                                  onClick={() => confirmDelete(() => removeQueue.mutateAsync(queue.id))}
                                >
                                  <IconTrash size={16} />
                                </ActionIcon>
                              </Group>
                            </Table.Td>
                          </Table.Tr>
                        ))}
                      </Table.Tbody>
                    </Table>
                  )}
                </Card>
              )
            })}
          </Stack>

          {sectorForm && <SectorFormModal key={sectorForm.sector?.id ?? 'new'} regionId={id} sector={sectorForm.sector} onClose={() => setSectorForm(undefined)} />}
          {queueForm && (
            <QueueFormModal
              key={queueForm.queue?.id ?? 'new'}
              gridSectorId={queueForm.sectorId}
              nextNumber={nextNumber}
              queue={queueForm.queue}
              onClose={() => setQueueForm(undefined)}
            />
          )}
        </>
      )}
    </QueryState>
  )
}
