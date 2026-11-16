import { Alert, Radio, Stack, Table, Text } from '@mantine/core'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { CreateWithAi } from '@/features/chat/CreateWithAi'
import { useCanCreateWithAi } from '@/features/chat/useCanCreateWithAi'
import { PluginSource } from '@/features/plugins/PluginLink'
import { api } from '@/shared/api/http'
import type { Algorithm, PagedResult } from '@/shared/api/types'
import { localName } from '@/shared/i18n/localName'
import { DataTable } from '@/shared/ui/DataTable'
import { notifyError, notifySaved } from '@/shared/ui/mutations'
import { PageHeader } from '@/shared/ui/PageHeader'
import { PAGE_SIZE, usePageParam } from '@/shared/ui/paging'
import { StatusText } from '@/shared/ui/StatusText'

export function AlgorithmsPage() {
  const { t, i18n } = useTranslation()
  const canCreateWithAi = useCanCreateWithAi()
  const client = useQueryClient()
  const [page, setPage] = usePageParam()
  const algorithms = useQuery({
    queryKey: ['algorithms', page],
    queryFn: () => api.get<PagedResult<Algorithm>>('/api/Algorithms', { page, pageSize: PAGE_SIZE }),
  })
  const select = useMutation({
    mutationFn: (key: string) => api.put<Algorithm>('/api/Algorithms/active', { key }),
    onSuccess: async () => {
      notifySaved()
      await Promise.all([
        client.invalidateQueries({ queryKey: ['algorithms'] }),
        client.invalidateQueries({ queryKey: ['calculations'] }),
      ])
    },
    onError: notifyError,
  })

  const items = algorithms.data?.items ?? []
  const active = items.find((a) => a.isActive)
  // Without a usable active algorithm no schedules are generated: say so instead of failing silently.
  const problem = algorithms.data && (!active ? 'algorithms.activeMissing' : !active.available ? 'algorithms.activeOff' : null)

  return (
    <Stack gap="md">
      <PageHeader title={t('nav.algorithms')} />
      {problem && (
        <Alert color="red" title={t('algorithms.problemTitle')}>
          {t(problem)}
        </Alert>
      )}
      <DataTable
        query={algorithms}
        page={page}
        onPageChange={setPage}
        rowKey={(a) => a.key}
        columns={[
          {
            header: t('algorithms.active'),
            width: 90,
            cell: (a) => (
              <Radio
                checked={a.isActive}
                disabled={!a.available || select.isPending}
                onChange={() => select.mutate(a.key)}
                aria-label={t('algorithms.makeActive', { name: localName(a.name, i18n.language) })}
              />
            ),
          },
          {
            header: t('common.name'),
            cell: (a) => (
              <Stack gap={0}>
                <Text size="sm">{localName(a.name, i18n.language)}</Text>
                <Text size="xs" c="dimmed" className="ps-mono">
                  {a.key}
                </Text>
              </Stack>
            ),
          },
          { header: t('plugins.source'), hideOnMobile: true, cell: (a) => <PluginSource plugin={a.plugin} /> },
          {
            header: t('common.status'),
            cell: (a) =>
              a.available ? (
                <StatusText color={a.isActive ? 'azure' : 'gray'}>
                  {a.isActive ? t('algorithms.inUse') : t('algorithms.ready')}
                </StatusText>
              ) : (
                <StatusText color="red">{t('algorithms.off')}</StatusText>
              ),
          },
        ]}
        appendRow={
          canCreateWithAi ? (
            <Table.Tr key="create-algorithm-with-ai">
              <Table.Td />
              <Table.Td>
                <CreateWithAi kind="solver" inTable />
              </Table.Td>
              <Table.Td />
              <Table.Td />
            </Table.Tr>
          ) : null
        }
      />
    </Stack>
  )
}
