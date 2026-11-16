import { Stack, Text } from '@mantine/core'
import { useTranslation } from 'react-i18next'
import { useRegionLabel } from '@/shared/i18n/regionName'
import { Link } from 'react-router'
import { DataTable } from '@/shared/ui/DataTable'
import { PageHeader } from '@/shared/ui/PageHeader'
import { usePageParam } from '@/shared/ui/paging'
import { useRegionList } from '../api'

/** Regions are a fixed set created by the system: the list is read-only. */
export function RegionsPage() {
  const { t } = useTranslation()
  const label = useRegionLabel()
  const [page, setPage] = usePageParam()
  const list = useRegionList(page)

  return (
    <Stack gap="md">
      <PageHeader title={t('nav.regions')} />
      <Text size="sm" c="dimmed">
        {t('regions.fixedHint')}
      </Text>
      <DataTable
        query={list}
        page={page}
        onPageChange={setPage}
        rowKey={(r) => r.id}
        columns={[
          { header: t('common.name'), cell: (r) => <Link to={`/regions/${r.id}`}>{label(r)}</Link> },
          {
            header: t('regions.code'),
            cell: (r) => (
              <Text size="xs" c="dimmed" className="ps-mono">
                {r.code.toUpperCase()}
              </Text>
            ),
          },
        ]}
      />
    </Stack>
  )
}
