import { ActionIcon, Button, Group, Modal, Stack, TextInput } from '@mantine/core'
import { DateInput } from '@mantine/dates'
import { useForm } from '@mantine/form'
import { IconEdit, IconTrash } from '@tabler/icons-react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { DateTime } from 'luxon'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { api } from '@/shared/api/http'
import type { PagedResult, PublicHoliday } from '@/shared/api/types'
import { DataTable } from '@/shared/ui/DataTable'
import { PAGE_SIZE, usePageParam } from '@/shared/ui/paging'
import { applyFieldErrors, confirmDelete, notifyError, notifySaved } from '@/shared/ui/mutations'
import { PageHeader } from '@/shared/ui/PageHeader'
import { RegionSelect } from '@/shared/ui/RegionSelect'
import { useRegionNames } from '@/shared/ui/regions'
import { formatDate, parseDate, toLocalDate } from '@/shared/time'

export function HolidaysPage() {
  const { t, i18n } = useTranslation()
  const client = useQueryClient()
  const regionName = useRegionNames()
  const [page, setPage] = usePageParam()
  const [regionId, setRegionId] = useState<string | null>(null)
  const [form, setForm] = useState<PublicHoliday | null | undefined>(undefined)
  const holidays = useQuery({
    queryKey: ['holidays', page, regionId],
    queryFn: () => api.get<PagedResult<PublicHoliday>>('/api/PublicHolidays', { page, pageSize: PAGE_SIZE, regionId }),
  })
  const remove = useMutation({
    mutationFn: (id: string) => api.delete(`/api/PublicHolidays/${id}`),
    onSuccess: () => client.invalidateQueries({ queryKey: ['holidays'] }),
  })

  return (
    <>
      <PageHeader title={t('nav.holidays')} actions={<Button onClick={() => setForm(null)}>{t('holidays.create')}</Button>} />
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
      </Group>
      <DataTable
        query={holidays}
        page={page}
        onPageChange={setPage}
        rowKey={(h) => h.id}
        columns={[
          { header: t('holidays.date'), cell: (h) => formatDate(h.date, i18n.language) },
          { header: t('common.name'), cell: (h) => h.name },
          { header: t('common.region'), cell: (h) => (h.regionId ? regionName(h.regionId) : t('holidays.national')) },
          {
            header: t('common.actions'),
            width: 100,
            cell: (h) => (
              <Group gap={4} wrap="nowrap">
                <ActionIcon variant="subtle" aria-label={t('common.edit')} onClick={() => setForm(h)}>
                  <IconEdit size={16} />
                </ActionIcon>
                <ActionIcon variant="subtle" color="red" aria-label={t('common.delete')} onClick={() => confirmDelete(() => remove.mutateAsync(h.id))}>
                  <IconTrash size={16} />
                </ActionIcon>
              </Group>
            ),
          },
        ]}
      />
      {form !== undefined && <HolidayModal key={form?.id ?? 'new'} holiday={form ?? undefined} onClose={() => setForm(undefined)} />}
    </>
  )
}

function HolidayModal({ holiday, onClose }: { holiday?: PublicHoliday; onClose: () => void }) {
  const { t } = useTranslation()
  const client = useQueryClient()
  const save = useMutation({
    mutationFn: (input: { date: string; name: string; regionId: string | null }) =>
      holiday ? api.put<PublicHoliday>(`/api/PublicHolidays/${holiday.id}`, input) : api.post<PublicHoliday>('/api/PublicHolidays', input),
    onSuccess: () => client.invalidateQueries({ queryKey: ['holidays'] }),
  })
  const form = useForm<{ date: string | null; name: string; regionId: string | null }>({
    initialValues: {
      date: holiday ? parseDate(holiday.date).toISODate() : DateTime.now().toISODate(),
      name: holiday?.name ?? '',
      regionId: holiday?.regionId ?? null,
    },
    validate: {
      date: (v) => (v ? null : t('common.required')),
      name: (v) => (v.trim() ? null : t('common.required')),
    },
  })

  const submit = form.onSubmit(async (values) => {
    try {
      await save.mutateAsync({
        date: toLocalDate(DateTime.fromISO(values.date ?? '')),
        name: values.name.trim(),
        regionId: values.regionId,
      })
      notifySaved()
      onClose()
    } catch (error) {
      if (!applyFieldErrors(form, error)) notifyError(error)
    }
  })

  return (
    <Modal opened onClose={onClose} title={holiday ? t('holidays.edit') : t('holidays.create')}>
      <form onSubmit={(e) => void submit(e)}>
        <Stack>
          <DateInput label={t('holidays.date')} valueFormat="DD.MM.YYYY" required {...form.getInputProps('date')} />
          <TextInput label={t('common.name')} required {...form.getInputProps('name')} />
          <RegionSelect label={t('common.region')} description={t('holidays.regionHint')} clearable placeholder={t('holidays.national')} {...form.getInputProps('regionId')} />
          <Group justify="flex-end">
            <Button variant="default" onClick={onClose}>
              {t('common.cancel')}
            </Button>
            <Button type="submit" loading={save.isPending}>
              {t('common.save')}
            </Button>
          </Group>
        </Stack>
      </form>
    </Modal>
  )
}
