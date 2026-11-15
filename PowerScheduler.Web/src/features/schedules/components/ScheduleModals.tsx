import { Button, Group, Modal, NumberInput, Select, Stack } from '@mantine/core'
import { DateTimePicker } from '@mantine/dates'
import { useForm } from '@mantine/form'
import { useTranslation } from 'react-i18next'
import type { ConsumerQueue, GridSector, ScheduleConstraintKind, ScheduleDetails } from '@/shared/api/types'
import { applyFieldErrors, notifyError, notifySaved } from '@/shared/ui/mutations'
import { fromPicker, toDurationString, toPicker } from '@/shared/time'
import { useAddConstraint, useAddSlot } from '../api'
import { queueLabel } from '../queueLabel'

function Buttons({ onClose, busy }: { onClose: () => void; busy: boolean }) {
  const { t } = useTranslation()
  return (
    <Group justify="flex-end">
      <Button variant="default" onClick={onClose}>
        {t('common.cancel')}
      </Button>
      <Button type="submit" loading={busy}>
        {t('common.save')}
      </Button>
    </Group>
  )
}

interface SlotProps {
  schedule: ScheduleDetails
  queues: ConsumerQueue[]
  onClose: () => void
}

export function AddSlotModal({ schedule, queues, onClose }: SlotProps) {
  const { t } = useTranslation()
  const add = useAddSlot(schedule.id)
  const form = useForm<{ queueId: string | null; startsAt: string | null; endsAt: string | null }>({
    initialValues: { queueId: null, startsAt: toPicker(schedule.startsAt), endsAt: toPicker(schedule.startsAt) },
    validate: {
      queueId: (v) => (v ? null : t('common.required')),
      startsAt: (v) => (v ? null : t('common.required')),
      endsAt: (v, values) => (v && v > (values.startsAt ?? '') ? null : t('schedules.endAfterStart')),
    },
  })

  const submit = form.onSubmit(async (values) => {
    const startsAt = fromPicker(values.startsAt)
    const endsAt = fromPicker(values.endsAt)
    if (!values.queueId || !startsAt || !endsAt) return
    try {
      await add.mutateAsync({ queueId: values.queueId, startsAt, endsAt })
      notifySaved()
      onClose()
    } catch (error) {
      if (!applyFieldErrors(form, error)) notifyError(error)
    }
  })

  return (
    <Modal opened onClose={onClose} title={t('schedules.addSlot')}>
      <form onSubmit={(e) => void submit(e)}>
        <Stack>
          <Select
            label={t('schedules.queue')}
            searchable
            required
            data={queues.map((q) => ({ value: q.id, label: queueLabel(q) }))}
            {...form.getInputProps('queueId')}
          />
          <DateTimePicker label={t('common.from')} valueFormat="DD.MM.YYYY HH:mm" required {...form.getInputProps('startsAt')} />
          <DateTimePicker label={t('common.to')} valueFormat="DD.MM.YYYY HH:mm" required {...form.getInputProps('endsAt')} />
          <Buttons onClose={onClose} busy={add.isPending} />
        </Stack>
      </form>
    </Modal>
  )
}

interface ConstraintProps {
  scheduleId: string
  queues: ConsumerQueue[]
  sectors: GridSector[]
  onClose: () => void
}

const KINDS: ScheduleConstraintKind[] = ['MaxOutageDuration', 'MinGapBetweenOutages', 'MaxConcurrentLoad']

export function AddConstraintModal({ scheduleId, queues, sectors, onClose }: ConstraintProps) {
  const { t } = useTranslation()
  const add = useAddConstraint(scheduleId)
  const form = useForm<{
    kind: ScheduleConstraintKind
    minutes: number | string
    loadMw: number | string
    queueId: string | null
    gridSectorId: string | null
  }>({
    initialValues: { kind: 'MaxOutageDuration', minutes: 120, loadMw: 100, queueId: null, gridSectorId: null },
  })
  const isLoad = form.values.kind === 'MaxConcurrentLoad'

  const submit = form.onSubmit(async (values) => {
    try {
      await add.mutateAsync(
        values.kind === 'MaxConcurrentLoad'
          ? { kind: values.kind, loadLimitMw: Number(values.loadMw), gridSectorId: values.gridSectorId }
          : { kind: values.kind, durationLimit: toDurationString(Number(values.minutes)), queueId: values.queueId },
      )
      notifySaved()
      onClose()
    } catch (error) {
      if (!applyFieldErrors(form, error)) notifyError(error)
    }
  })

  return (
    <Modal opened onClose={onClose} title={t('schedules.addConstraint')}>
      <form onSubmit={(e) => void submit(e)}>
        <Stack>
          <Select
            label={t('schedules.constraintKind')}
            allowDeselect={false}
            data={KINDS.map((k) => ({ value: k, label: t(`schedules.kind.${k}`) }))}
            {...form.getInputProps('kind')}
          />
          {isLoad ? (
            <>
              <NumberInput label={`${t('schedules.loadLimit')}, ${t('common.mw')}`} min={0} decimalScale={2} {...form.getInputProps('loadMw')} />
              <Select
                label={t('schedules.sector')}
                description={t('schedules.scopeHint')}
                clearable
                data={sectors.map((s) => ({ value: s.id, label: s.name }))}
                {...form.getInputProps('gridSectorId')}
              />
            </>
          ) : (
            <>
              <NumberInput label={t('schedules.durationMinutes')} min={1} allowDecimal={false} {...form.getInputProps('minutes')} />
              <Select
                label={t('schedules.queue')}
                description={t('schedules.scopeHint')}
                clearable
                searchable
                data={queues.map((q) => ({ value: q.id, label: queueLabel(q) }))}
                {...form.getInputProps('queueId')}
              />
            </>
          )}
          <Buttons onClose={onClose} busy={add.isPending} />
        </Stack>
      </form>
    </Modal>
  )
}
