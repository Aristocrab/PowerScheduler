import { ActionIcon, Button, Group } from '@mantine/core'
import { IconEdit, IconTrash } from '@tabler/icons-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import type { Region } from '@/shared/api/types'
import { DataTable } from '@/shared/ui/DataTable'
import { usePageParam } from '@/shared/ui/paging'
import { confirmDelete } from '@/shared/ui/mutations'
import { PageHeader } from '@/shared/ui/PageHeader'
import { useDeleteRegion, useRegionList } from '../api'
import { RegionFormModal } from './RegionFormModal'

export function RegionsPage() {
  const { t } = useTranslation()
  const [page, setPage] = usePageParam()
  const list = useRegionList(page)
  const remove = useDeleteRegion()
  // undefined = closed, null = creating, Region = editing
  const [form, setForm] = useState<Region | null | undefined>(undefined)

  return (
    <>
      <PageHeader title={t('nav.regions')} actions={<Button onClick={() => setForm(null)}>{t('regions.create')}</Button>} />
      <DataTable
        query={list}
        page={page}
        onPageChange={setPage}
        rowKey={(r) => r.id}
        columns={[
          { header: t('common.name'), cell: (r) => <Link to={`/regions/${r.id}`}>{r.name}</Link> },
          { header: t('regions.code'), cell: (r) => r.code },
          {
            header: t('common.actions'),
            width: 100,
            cell: (r) => (
              <Group gap={4} wrap="nowrap">
                <ActionIcon variant="subtle" aria-label={t('common.edit')} onClick={() => setForm(r)}>
                  <IconEdit size={16} />
                </ActionIcon>
                <ActionIcon
                  variant="subtle"
                  color="red"
                  aria-label={t('common.delete')}
                  onClick={() => confirmDelete(() => remove.mutateAsync(r.id))}
                >
                  <IconTrash size={16} />
                </ActionIcon>
              </Group>
            ),
          },
        ]}
      />
      {form !== undefined && <RegionFormModal key={form?.id ?? 'new'} region={form ?? undefined} onClose={() => setForm(undefined)} />}
    </>
  )
}
