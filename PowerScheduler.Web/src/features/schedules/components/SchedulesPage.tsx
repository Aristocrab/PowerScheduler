import { Button, Group, Modal, Select, Stack, TextInput } from '@mantine/core'
import { DateTimePicker } from '@mantine/dates'
import { useForm } from '@mantine/form'
import { DateTime } from 'luxon'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate } from 'react-router'
import type { Schedule, ScheduleStatus } from '@/shared/api/types'
import { DataTable } from '@/shared/ui/DataTable'
import { usePageParam } from '@/shared/ui/paging'
import { applyFieldErrors, notifyError, notifySaved } from '@/shared/ui/mutations'
import { PageHeader } from '@/shared/ui/PageHeader'
import { StatusText } from '@/shared/ui/StatusText'
import { RegionSelect } from '@/shared/ui/RegionSelect'
import { useRegionNames } from '@/shared/ui/regions'
import { formatDateTime, fromPicker } from '@/shared/time'
import { useCreateSchedule, useScheduleList } from '../api'

export function StatusBadge({ status }: { status: ScheduleStatus }) {
  const { t } = useTranslation()
  return (
    <StatusText color={status === 'Published' ? 'green' : 'gray'}>
      {t(`schedules.status.${status}`)}
    </StatusText>
  )
}

export function SchedulesPage() {
  const { t, i18n } = useTranslation()
  const regionName = useRegionNames()
  const [page, setPage] = usePageParam()
  const [regionId, setRegionId] = useState<string | null>(null)
  const [status, setStatus] = useState<ScheduleStatus | null>(null)
  const [creating, setCreating] = useState(false)
  const list = useScheduleList(page, regionId, status)

  return (
    <>
      <PageHeader title={t('nav.schedules')} actions={<Button onClick={() => setCreating(true)}>{t('schedules.create')}</Button>} />
      <Group mb="sm">
        <RegionSelect
          clearable
          placeholder={t('common.allRegions')}
          value={regionId}
          onChange={(value) => {
            setRegionId(value)
            setPage(1)
          }}
        />
        <Select
          clearable
          placeholder={t('common.status')}
          data={(['Draft', 'Published'] as const).map((s) => ({ value: s, label: t(`schedules.status.${s}`) }))}
          value={status}
          onChange={(value) => {
            setStatus(value as ScheduleStatus | null)
            setPage(1)
          }}
        />
      </Group>
      <DataTable
        query={list}
        page={page}
        onPageChange={setPage}
        rowKey={(s: Schedule) => s.id}
        columns={[
          { header: t('common.name'), cell: (s) => <Link to={`/schedules/${s.id}`}>{s.name}</Link> },
          { header: t('common.region'), cell: (s) => regionName(s.regionId) },
          { header: t('schedules.period'), cell: (s) => `${formatDateTime(s.startsAt, i18n.language)} — ${formatDateTime(s.endsAt, i18n.language)}` },
          { header: t('common.status'), cell: (s) => <StatusBadge status={s.status} /> },
        ]}
      />
      {creating && <CreateScheduleModal onClose={() => setCreating(false)} />}
    </>
  )
}

function CreateScheduleModal({ onClose }: { onClose: () => void }) {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const create = useCreateSchedule()
  const start = DateTime.now().startOf('day')
  const form = useForm<{ regionId: string | null; name: string; startsAt: string | null; endsAt: string | null }>({
    initialValues: {
      regionId: null,
      name: '',
      startsAt: start.toFormat('yyyy-MM-dd HH:mm:ss'),
      endsAt: start.plus({ days: 1 }).toFormat('yyyy-MM-dd HH:mm:ss'),
    },
    validate: {
      regionId: (v) => (v ? null : t('common.required')),
      name: (v) => (v.trim() ? null : t('common.required')),
      startsAt: (v) => (v ? null : t('common.required')),
      endsAt: (v, values) => {
        if (!v) return t('common.required')
        return v > (values.startsAt ?? '') ? null : t('schedules.endAfterStart')
      },
    },
  })

  const submit = form.onSubmit(async (values) => {
    const startsAt = fromPicker(values.startsAt)
    const endsAt = fromPicker(values.endsAt)
    if (!values.regionId || !startsAt || !endsAt) return
    try {
      const created = await create.mutateAsync({ regionId: values.regionId, name: values.name.trim(), startsAt, endsAt })
      notifySaved()
      onClose()
      void navigate(`/schedules/${created.id}`)
    } catch (error) {
      if (!applyFieldErrors(form, error)) notifyError(error)
    }
  })

  return (
    <Modal opened onClose={onClose} title={t('schedules.create')}>
      <form onSubmit={(e) => void submit(e)}>
        <Stack>
          <RegionSelect label={t('common.region')} required {...form.getInputProps('regionId')} />
          <TextInput label={t('common.name')} required {...form.getInputProps('name')} />
          <DateTimePicker label={t('common.from')} valueFormat="DD.MM.YYYY HH:mm" required {...form.getInputProps('startsAt')} />
          <DateTimePicker label={t('common.to')} valueFormat="DD.MM.YYYY HH:mm" required {...form.getInputProps('endsAt')} />
          <Group justify="flex-end">
            <Button variant="default" onClick={onClose}>
              {t('common.cancel')}
            </Button>
            <Button type="submit" loading={create.isPending}>
              {t('common.save')}
            </Button>
          </Group>
        </Stack>
      </form>
    </Modal>
  )
}
