import { Stack, Text } from '@mantine/core'
import { useQuery } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { api } from '@/shared/api/http'
import type { Calculation, CalculationStatus, PagedResult } from '@/shared/api/types'
import { formatDateTime } from '@/shared/time'
import { DataTable } from '@/shared/ui/DataTable'
import { PageHeader } from '@/shared/ui/PageHeader'
import { PAGE_SIZE, usePageParam } from '@/shared/ui/paging'
import { useRegionNames } from '@/shared/ui/regions'
import { StatusText } from '@/shared/ui/StatusText'

const ACTIVE: CalculationStatus[] = ['Pending', 'Running']
const STATUS_COLOR: Record<CalculationStatus, 'gray' | 'azure' | 'green' | 'red'> = {
  Pending: 'gray',
  Running: 'azure',
  Succeeded: 'green',
  Failed: 'red',
}

/** The history of automatic schedule generations; runs are started by the system, never by hand. */
export function CalculationsPage() {
  const { t, i18n } = useTranslation()
  const regionName = useRegionNames()
  const [page, setPage] = usePageParam()
  // Status is read by polling: refetch every 2s while any run on the page is still active.
  const list = useQuery({
    queryKey: ['calculations', page],
    queryFn: () => api.get<PagedResult<Calculation>>('/api/Calculations', { page, pageSize: PAGE_SIZE }),
    refetchInterval: (query) => (query.state.data?.items.some((c) => ACTIVE.includes(c.status)) ? 2_000 : false),
  })

  return (
    <Stack gap="md">
      <PageHeader title={t('nav.calculations')} />
      <Text size="sm" c="dimmed">
        {t('calculations.hint')}
      </Text>
      <DataTable
        query={list}
        page={page}
        onPageChange={setPage}
        rowKey={(c) => c.id}
        columns={[
          { header: t('common.region'), cell: (c) => regionName(c.regionId) },
          {
            header: t('calculations.solver'),
            hideOnMobile: true,
            cell: (c) => (
              <Text size="xs" c="dimmed" className="ps-mono">
                {c.solverKey || '—'}
              </Text>
            ),
          },
          {
            header: t('common.status'),
            cell: (c) => (
              <Stack gap={2}>
                <StatusText color={STATUS_COLOR[c.status]}>{t(`calculations.status.${c.status}`)}</StatusText>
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
          { header: t('calculations.slots'), hideOnMobile: true, cell: (c) => (c.status === 'Succeeded' ? c.resultSlotCount : '—') },
          { header: t('calculations.created'), hideOnMobile: true, cell: (c) => formatDateTime(c.createdAt, i18n.language) },
        ]}
      />
    </Stack>
  )
}
