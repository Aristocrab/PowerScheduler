import { Button, Group, Modal, NumberInput, Select, Stack, TextInput } from '@mantine/core'
import { useForm } from '@mantine/form'
import { useTranslation } from 'react-i18next'
import type { ConsumerPriority, ConsumerQueue, GridSector } from '@/shared/api/types'
import { applyFieldErrors, notifyError, notifySaved } from '@/shared/ui/mutations'
import { useSaveQueue, useSaveSector } from '../api'

const PRIORITIES: ConsumerPriority[] = ['Low', 'Normal', 'High', 'Critical']

interface SectorProps {
  regionId: string
  sector?: GridSector
  onClose: () => void
}

export function SectorFormModal({ regionId, sector, onClose }: SectorProps) {
  const { t } = useTranslation()
  const save = useSaveSector(regionId, sector?.id)
  const form = useForm({
    initialValues: { name: sector?.name ?? '', capacityMw: Number(sector?.capacityMw ?? 100) },
    validate: {
      name: (v) => (v.trim() ? null : t('common.required')),
      capacityMw: (v) => (v > 0 ? null : t('common.positive')),
    },
  })

  const submit = form.onSubmit(async (values) => {
    try {
      await save.mutateAsync({ name: values.name.trim(), capacityMw: values.capacityMw })
      notifySaved()
      onClose()
    } catch (error) {
      if (!applyFieldErrors(form, error)) notifyError(error)
    }
  })

  return (
    <Modal opened onClose={onClose} title={sector ? t('regions.editSector') : t('regions.addSector')}>
      <form onSubmit={(e) => void submit(e)}>
        <Stack>
          <TextInput label={t('common.name')} required {...form.getInputProps('name')} />
          <NumberInput
            label={`${t('regions.capacity')}, ${t('common.mw')}`}
            min={0}
            decimalScale={2}
            required
            {...form.getInputProps('capacityMw')}
          />
          <FormButtons onClose={onClose} busy={save.isPending} />
        </Stack>
      </form>
    </Modal>
  )
}

interface QueueProps {
  gridSectorId: string
  nextNumber: number
  queue?: ConsumerQueue
  onClose: () => void
}

export function QueueFormModal({ gridSectorId, nextNumber, queue, onClose }: QueueProps) {
  const { t } = useTranslation()
  const save = useSaveQueue(gridSectorId, queue?.id)
  const form = useForm({
    initialValues: {
      number: queue?.number ?? nextNumber,
      name: queue?.name ?? '',
      priority: (queue?.priority ?? 'Normal') as ConsumerPriority,
      loadMw: Number(queue?.loadMw ?? 10),
    },
    validate: {
      name: (v) => (v.trim() ? null : t('common.required')),
      loadMw: (v) => (v > 0 ? null : t('common.positive')),
    },
  })

  const submit = form.onSubmit(async (values) => {
    try {
      await save.mutateAsync({ ...values, name: values.name.trim() })
      notifySaved()
      onClose()
    } catch (error) {
      if (!applyFieldErrors(form, error)) notifyError(error)
    }
  })

  return (
    <Modal opened onClose={onClose} title={queue ? t('regions.editQueue') : t('regions.addQueue')}>
      <form onSubmit={(e) => void submit(e)}>
        <Stack>
          <NumberInput
            label={t('regions.queueNumber')}
            min={1}
            allowDecimal={false}
            disabled={queue !== undefined}
            required
            {...form.getInputProps('number')}
          />
          <TextInput label={t('common.name')} required {...form.getInputProps('name')} />
          <Select
            label={t('regions.priority')}
            data={PRIORITIES.map((p) => ({ value: p, label: t(`priority.${p}`) }))}
            allowDeselect={false}
            {...form.getInputProps('priority')}
          />
          <NumberInput
            label={`${t('regions.load')}, ${t('common.mw')}`}
            min={0}
            decimalScale={2}
            required
            {...form.getInputProps('loadMw')}
          />
          <FormButtons onClose={onClose} busy={save.isPending} />
        </Stack>
      </form>
    </Modal>
  )
}

function FormButtons({ onClose, busy }: { onClose: () => void; busy: boolean }) {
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
