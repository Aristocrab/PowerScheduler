import { ActionIcon, Alert, Anchor, Button, Card, Group, Modal, Stack, Table, Text, TextInput } from '@mantine/core'
import { IconEdit, IconPlus, IconTrash } from '@tabler/icons-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useParams } from 'react-router'
import { useQueues, useRegionDetails } from '@/features/regions/api'
import type { ConsumerQueue, ScheduleDetails } from '@/shared/api/types'
import { confirmDelete, notifyError, notifySaved } from '@/shared/ui/mutations'
import { PageHeader } from '@/shared/ui/PageHeader'
import { QueryState } from '@/shared/ui/QueryState'
import { formatDateTime, formatDuration } from '@/shared/time'
import { useDeleteSchedule, usePublishSchedule, useRemoveConstraint, useRemoveSlot, useRenameSchedule, useSchedule } from '../api'
import { queueLabel } from '../queueLabel'
import { AddConstraintModal, AddSlotModal } from './ScheduleModals'
import { StatusBadge } from './SchedulesPage'

export function ScheduleDetailPage() {
  const { id = '' } = useParams()
  const schedule = useSchedule(id)
  return <QueryState query={schedule}>{(data) => <Details schedule={data} />}</QueryState>
}

function Details({ schedule }: { schedule: ScheduleDetails }) {
  const { t, i18n } = useTranslation()
  const navigate = useNavigate()
  const queues = useQueues(schedule.regionId)
  const region = useRegionDetails(schedule.regionId)
  const publish = usePublishSchedule(schedule.id)
  const remove = useDeleteSchedule()
  const removeSlot = useRemoveSlot(schedule.id)
  const removeConstraint = useRemoveConstraint(schedule.id)
  const [modal, setModal] = useState<'slot' | 'constraint' | 'rename' | null>(null)

  const queueList: ConsumerQueue[] = queues.data ?? []
  const queueById = new Map(queueList.map((q) => [q.id, q]))
  const sectors = region.data?.gridSectors ?? []
  const sectorName = (sectorId: string | null | undefined) => sectors.find((s) => s.id === sectorId)?.name
  const slots = [...schedule.slots].sort((a, b) => a.startsAt.localeCompare(b.startsAt))
  const isDraft = schedule.status === 'Draft'

  return (
    <>
      <Anchor component={Link} to="/schedules" size="sm">
        ← {t('nav.schedules')}
      </Anchor>
      <PageHeader
        title={schedule.name}
        actions={
          <>
            <StatusBadge status={schedule.status} />
            <ActionIcon variant="subtle" aria-label={t('common.edit')} onClick={() => setModal('rename')}>
              <IconEdit size={16} />
            </ActionIcon>
            {isDraft && (
              <Button
                loading={publish.isPending}
                onClick={() =>
                  publish.mutate(undefined, {
                    onSuccess: notifySaved,
                    onError: notifyError,
                  })
                }
              >
                {t('schedules.publish')}
              </Button>
            )}
            <Button
              color="red"
              variant="light"
              onClick={() =>
                confirmDelete(async () => {
                  await remove.mutateAsync(schedule.id)
                  void navigate('/schedules')
                })
              }
            >
              {t('common.delete')}
            </Button>
          </>
        }
      />
      <Text c="dimmed" size="sm" mb="md">
        {formatDateTime(schedule.startsAt, i18n.language)} — {formatDateTime(schedule.endsAt, i18n.language)}
      </Text>

      {schedule.violations.length > 0 && (
        <Alert color="red" title={t('schedules.violations')} mb="md">
          <Stack gap={2}>
            {schedule.violations.map((v) => (
              <Text key={`${v.constraintId}-${v.message}`} size="sm">
                {t(`schedules.kind.${v.kind}`)}: {v.message}
              </Text>
            ))}
          </Stack>
        </Alert>
      )}

      <Stack gap="md">
        <Card withBorder>
          <Group justify="space-between" mb="xs">
            <Text className="ps-heading">{t('schedules.slots')}</Text>
            <Button size="xs" leftSection={<IconPlus size={14} />} onClick={() => setModal('slot')}>
              {t('schedules.addSlot')}
            </Button>
          </Group>
          {slots.length === 0 ? (
            <Text c="dimmed" size="sm">
              {t('common.empty')}
            </Text>
          ) : (
            <Table.ScrollContainer minWidth={500}>
              <Table verticalSpacing={4}>
                <Table.Thead>
                  <Table.Tr>
                    <Table.Th>{t('schedules.queue')}</Table.Th>
                    <Table.Th>{t('common.from')}</Table.Th>
                    <Table.Th>{t('common.to')}</Table.Th>
                    <Table.Th>{t('regions.load')}</Table.Th>
                    <Table.Th />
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
                          {Number(slot.loadMw).toFixed(1)} {t('common.mw')}
                        </Table.Td>
                        <Table.Td w={50}>
                          <ActionIcon
                            variant="subtle"
                            color="red"
                            aria-label={t('common.delete')}
                            onClick={() => confirmDelete(() => removeSlot.mutateAsync(slot.id))}
                          >
                            <IconTrash size={16} />
                          </ActionIcon>
                        </Table.Td>
                      </Table.Tr>
                    )
                  })}
                </Table.Tbody>
              </Table>
            </Table.ScrollContainer>
          )}
        </Card>

        <Card withBorder>
          <Group justify="space-between" mb="xs">
            <Text className="ps-heading">{t('schedules.constraints')}</Text>
            <Button size="xs" leftSection={<IconPlus size={14} />} onClick={() => setModal('constraint')}>
              {t('schedules.addConstraint')}
            </Button>
          </Group>
          {schedule.constraints.length === 0 ? (
            <Text c="dimmed" size="sm">
              {t('common.empty')}
            </Text>
          ) : (
            <Table verticalSpacing={4}>
              <Table.Tbody>
                {schedule.constraints.map((constraint) => {
                  const queue = constraint.queueId ? queueById.get(constraint.queueId) : undefined
                  const scope = queue ? queueLabel(queue) : (sectorName(constraint.gridSectorId) ?? t('schedules.allScope'))
                  const limit = constraint.durationLimit
                    ? formatDuration(constraint.durationLimit)
                    : `${Number(constraint.loadLimitMw ?? 0).toFixed(1)} ${t('common.mw')}`
                  return (
                    <Table.Tr key={constraint.id}>
                      <Table.Td>{t(`schedules.kind.${constraint.kind}`)}</Table.Td>
                      <Table.Td>{limit}</Table.Td>
                      <Table.Td>{scope}</Table.Td>
                      <Table.Td w={50}>
                        <ActionIcon
                          variant="subtle"
                          color="red"
                          aria-label={t('common.delete')}
                          onClick={() => confirmDelete(() => removeConstraint.mutateAsync(constraint.id))}
                        >
                          <IconTrash size={16} />
                        </ActionIcon>
                      </Table.Td>
                    </Table.Tr>
                  )
                })}
              </Table.Tbody>
            </Table>
          )}
        </Card>
      </Stack>

      {modal === 'slot' && <AddSlotModal schedule={schedule} queues={queueList} onClose={() => setModal(null)} />}
      {modal === 'constraint' && (
        <AddConstraintModal scheduleId={schedule.id} queues={queueList} sectors={sectors} onClose={() => setModal(null)} />
      )}
      {modal === 'rename' && <RenameModal schedule={schedule} onClose={() => setModal(null)} />}
    </>
  )
}

function RenameModal({ schedule, onClose }: { schedule: ScheduleDetails; onClose: () => void }) {
  const { t } = useTranslation()
  const rename = useRenameSchedule(schedule.id)
  const [name, setName] = useState(schedule.name)

  return (
    <Modal opened onClose={onClose} title={t('common.edit')}>
      <Stack>
        <TextInput label={t('common.name')} value={name} onChange={(e) => setName(e.currentTarget.value)} data-autofocus />
        <Group justify="flex-end">
          <Button variant="default" onClick={onClose}>
            {t('common.cancel')}
          </Button>
          <Button
            loading={rename.isPending}
            disabled={!name.trim()}
            onClick={() =>
              rename.mutate(name.trim(), {
                onSuccess: () => {
                  notifySaved()
                  onClose()
                },
                onError: notifyError,
              })
            }
          >
            {t('common.save')}
          </Button>
        </Group>
      </Stack>
    </Modal>
  )
}
