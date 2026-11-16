import { Button, Group, NumberInput, Stack, Text } from '@mantine/core'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useRegionLabel } from '@/shared/i18n/regionName'
import { api } from '@/shared/api/http'
import type { PagedResult, RegionCapacity } from '@/shared/api/types'
import { DataTable } from '@/shared/ui/DataTable'
import { notifyError, notifySaved } from '@/shared/ui/mutations'
import { PageHeader } from '@/shared/ui/PageHeader'
import { PAGE_SIZE, usePageParam } from '@/shared/ui/paging'
import { StatusText } from '@/shared/ui/StatusText'

export function CapacityPage() {
  const { t } = useTranslation()
  const label = useRegionLabel()
  const [page, setPage] = usePageParam()
  const capacity = useQuery({
    queryKey: ['capacity', page],
    queryFn: () => api.get<PagedResult<RegionCapacity>>('/api/Capacity', { page, pageSize: PAGE_SIZE }),
  })

  return (
    <Stack gap="md">
      <PageHeader title={t('nav.capacity')} />
      <Text size="sm" c="dimmed">
        {t('capacity.hint')}
      </Text>
      <DataTable
        query={capacity}
        page={page}
        onPageChange={setPage}
        rowKey={(r) => r.regionId}
        columns={[
          { header: t('common.region'), cell: (r) => label(r) },
          {
            header: t('capacity.totalLoad'),
            cell: (r) => (
              <span className="ps-mono">
                {Number(r.totalLoadMw).toFixed(1)} {t('common.mw')}
              </span>
            ),
          },
          {
            header: t('capacity.capacity'),
            width: 260,
            cell: (r) => <CapacityEditor key={`${r.regionId}-${String(r.capacityMw)}`} row={r} />,
          },
          { header: t('common.status'), cell: (r) => <State row={r} /> },
        ]}
      />
    </Stack>
  )
}

function State({ row }: { row: RegionCapacity }) {
  const { t } = useTranslation()
  if (row.capacityMw === null || row.capacityMw === undefined) {
    return <StatusText>{t('capacity.notSet')}</StatusText>
  }
  const deficit = Number(row.deficitMw ?? 0)
  return deficit > 0 ? (
    <StatusText color="azure">{t('capacity.deficit', { mw: deficit.toFixed(1) })}</StatusText>
  ) : (
    <StatusText color="green">{t('capacity.sufficient')}</StatusText>
  )
}

function CapacityEditor({ row }: { row: RegionCapacity }) {
  const { t } = useTranslation()
  const client = useQueryClient()
  const saved = row.capacityMw === null || row.capacityMw === undefined ? '' : Number(row.capacityMw)
  const [value, setValue] = useState<number | string>(saved)
  const save = useMutation({
    mutationFn: (capacityMw: number | null) => api.put<RegionCapacity>(`/api/Capacity/${row.regionId}`, { capacityMw }),
    onSuccess: async () => {
      notifySaved()
      // New capacity rebuilds the region's schedules, so everything built from them changes too.
      await Promise.all(
        ['capacity', 'schedules', 'calculations', 'overview'].map((key) => client.invalidateQueries({ queryKey: [key] })),
      )
    },
    onError: notifyError,
  })
  const next = value === '' ? null : Number(value)
  const dirty = next !== (saved === '' ? null : saved)

  return (
    <Group gap="xs" wrap="nowrap">
      <NumberInput
        value={value}
        onChange={setValue}
        min={0}
        decimalScale={2}
        placeholder={t('capacity.notSet')}
        rightSection={<Text size="xs" c="dimmed">{t('common.mw')}</Text>}
        rightSectionWidth={44}
        aria-label={t('capacity.capacity')}
        w={150}
      />
      <Button size="xs" disabled={!dirty} loading={save.isPending} onClick={() => save.mutate(next)}>
        {t('common.save')}
      </Button>
    </Group>
  )
}
