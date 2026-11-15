import { Button, Group, Modal, NumberInput, Select, Stack, Text } from '@mantine/core'
import { useForm } from '@mantine/form'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { useScheduleOptions } from '@/features/schedules/api'
import { api } from '@/shared/api/http'
import type { Calculation, CalculationStatus, PagedResult, Solver } from '@/shared/api/types'
import { DataTable } from '@/shared/ui/DataTable'
import { PAGE_SIZE, usePageParam } from '@/shared/ui/paging'
import { applyFieldErrors, notifyError, notifySaved } from '@/shared/ui/mutations'
import { PageHeader } from '@/shared/ui/PageHeader'
import { StatusText } from '@/shared/ui/StatusText'
import { formatDateTime, formatDuration, toDurationString } from '@/shared/time'

const ACTIVE: CalculationStatus[] = ['Pending', 'Running']
const STATUS_COLOR: Record<CalculationStatus, 'gray' | 'azure' | 'green' | 'red'> = {
  Pending: 'gray',
  Running: 'azure',
  Succeeded: 'green',
  Failed: 'red',
}

function useSolvers() {
  return useQuery({
    queryKey: ['solvers'],
    queryFn: async () => (await api.get<PagedResult<Solver>>('/api/Calculations/solvers', { page: 1, pageSize: 100 })).items,
  })
}

export function CalculationsPage() {
  const { t, i18n } = useTranslation()
  const [page, setPage] = usePageParam()
  const [creating, setCreating] = useState(false)
  const schedules = useScheduleOptions()
  const solvers = useSolvers()
  // Status is read by polling: refetch every 2s while any job on the page is still active.
  const list = useQuery({
    queryKey: ['calculations', page],
    queryFn: () => api.get<PagedResult<Calculation>>('/api/Calculations', { page, pageSize: PAGE_SIZE }),
    refetchInterval: (query) => (query.state.data?.items.some((c) => ACTIVE.includes(c.status)) ? 2_000 : false),
  })
  const scheduleName = (id: string) => schedules.data?.find((s) => s.id === id)?.name ?? '—'
  const solverName = (key: string) => solvers.data?.find((s) => s.key === key)?.displayName ?? key

  return (
    <>
      <PageHeader title={t('nav.calculations')} actions={<Button onClick={() => setCreating(true)}>{t('calculations.create')}</Button>} />
      <DataTable
        query={list}
        page={page}
        onPageChange={setPage}
        rowKey={(c) => c.id}
        columns={[
          { header: t('calculations.schedule'), cell: (c) => <Link to={`/schedules/${c.scheduleId}`}>{scheduleName(c.scheduleId)}</Link> },
          { header: t('calculations.solver'), cell: (c) => solverName(c.solverKey) },
          {
            header: t('calculations.parameters'),
            cell: (c) => (
              <Text size="xs" c="dimmed">
                {formatDuration(c.slotLength)} · {c.outageSlotsPerQueue}× · ≤{c.maxConcurrentQueues}
              </Text>
            ),
          },
          {
            header: t('common.status'),
            cell: (c) => (
              <Stack gap={2}>
                <StatusText color={STATUS_COLOR[c.status]}>
                  {t(`calculations.status.${c.status}`)}
                </StatusText>
                {c.error && (
                  <Text size="xs" c="red">
                    {c.error}
                  </Text>
                )}
                {c.warnings.map((w) => (
                  <Text key={w} size="xs" c="yellow">
                    {w}
                  </Text>
                ))}
              </Stack>
            ),
          },
          { header: t('calculations.slots'), cell: (c) => (c.status === 'Succeeded' ? c.resultSlotCount : '—') },
          { header: t('calculations.created'), cell: (c) => formatDateTime(c.createdAt, i18n.language) },
        ]}
      />
      {creating && <CreateModal onClose={() => setCreating(false)} />}
    </>
  )
}

function CreateModal({ onClose }: { onClose: () => void }) {
  const { t } = useTranslation()
  const client = useQueryClient()
  const schedules = useScheduleOptions()
  const solvers = useSolvers()
  const create = useMutation({
    mutationFn: (input: {
      scheduleId: string
      solverKey: string
      slotLength: string
      outageSlotsPerQueue: number
      maxConcurrentQueues: number
    }) => api.post<Calculation>('/api/Calculations', input),
    onSuccess: () => client.invalidateQueries({ queryKey: ['calculations'] }),
  })
  const form = useForm<{
    scheduleId: string | null
    solverKey: string | null
    slotMinutes: number | string
    slots: number | string
    concurrent: number | string
  }>({
    initialValues: { scheduleId: null, solverKey: null, slotMinutes: 60, slots: 1, concurrent: 1 },
    validate: {
      scheduleId: (v) => (v ? null : t('common.required')),
      solverKey: (v) => (v ? null : t('common.required')),
      slotMinutes: (v) => (Number(v) >= 5 && Number(v) <= 1440 ? null : t('calculations.slotLengthRange')),
    },
  })
  const drafts = (schedules.data ?? []).filter((s) => s.status === 'Draft')

  const submit = form.onSubmit(async (values) => {
    if (!values.scheduleId || !values.solverKey) return
    try {
      await create.mutateAsync({
        scheduleId: values.scheduleId,
        solverKey: values.solverKey,
        slotLength: toDurationString(Number(values.slotMinutes)),
        outageSlotsPerQueue: Number(values.slots),
        maxConcurrentQueues: Number(values.concurrent),
      })
      notifySaved()
      onClose()
    } catch (error) {
      if (!applyFieldErrors(form, error)) notifyError(error)
    }
  })

  return (
    <Modal opened onClose={onClose} title={t('calculations.create')}>
      <form onSubmit={(e) => void submit(e)}>
        <Stack>
          <Select
            label={t('calculations.schedule')}
            description={t('calculations.draftOnly')}
            searchable
            required
            data={drafts.map((s) => ({ value: s.id, label: s.name }))}
            {...form.getInputProps('scheduleId')}
          />
          <Select
            label={t('calculations.solver')}
            required
            data={(solvers.data ?? []).filter((s) => s.enabled).map((s) => ({ value: s.key, label: s.displayName }))}
            {...form.getInputProps('solverKey')}
          />
          <NumberInput label={t('calculations.slotLength')} min={5} max={1440} allowDecimal={false} {...form.getInputProps('slotMinutes')} />
          <NumberInput label={t('calculations.outageSlots')} min={1} allowDecimal={false} {...form.getInputProps('slots')} />
          <NumberInput label={t('calculations.maxConcurrent')} min={1} allowDecimal={false} {...form.getInputProps('concurrent')} />
          <Group justify="flex-end">
            <Button variant="default" onClick={onClose}>
              {t('common.cancel')}
            </Button>
            <Button type="submit" loading={create.isPending}>
              {t('calculations.start')}
            </Button>
          </Group>
        </Stack>
      </form>
    </Modal>
  )
}

