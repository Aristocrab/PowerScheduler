import { Alert, Badge, Group, Loader, Stack, Switch, Text } from '@mantine/core'
import { Dropzone } from '@mantine/dropzone'
import { IconPuzzle, IconUpload } from '@tabler/icons-react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { api } from '@/shared/api/http'
import type { PagedResult, Plugin } from '@/shared/api/types'
import { DataTable } from '@/shared/ui/DataTable'
import { PAGE_SIZE, usePageParam } from '@/shared/ui/paging'
import { notifyError, notifySaved } from '@/shared/ui/mutations'
import { PageHeader } from '@/shared/ui/PageHeader'

export function PluginsPage() {
  const { t } = useTranslation()
  const client = useQueryClient()
  const [page, setPage] = usePageParam()
  const plugins = useQuery({
    queryKey: ['plugins', page],
    queryFn: () => api.get<PagedResult<Plugin>>('/api/Plugins', { page, pageSize: PAGE_SIZE }),
  })
  const refresh = () => Promise.all([client.invalidateQueries({ queryKey: ['plugins'] }), client.invalidateQueries({ queryKey: ['factors'] }), client.invalidateQueries({ queryKey: ['solvers'] })])

  const toggle = useMutation({
    mutationFn: (plugin: Plugin) => api.post<Plugin>(`/api/Plugins/${plugin.id}/${plugin.enabled ? 'disable' : 'enable'}`),
    onSuccess: refresh,
    onError: notifyError,
  })
  const upload = useMutation({
    mutationFn: (file: File) => {
      const form = new FormData()
      form.append('file', file)
      return api.upload<Plugin>('/api/Plugins/upload', form)
    },
    onSuccess: async () => {
      notifySaved()
      await refresh()
    },
    onError: notifyError,
  })

  return (
    <Stack>
      <PageHeader title={t('nav.plugins')} />
      <Dropzone
        onDrop={(files) => files[0] && upload.mutate(files[0])}
        accept={{ 'application/x-msdownload': ['.dll'], 'application/octet-stream': ['.dll'] }}
        multiple={false}
        loading={upload.isPending}
      >
        <Group justify="center" gap="md" mih={90} style={{ pointerEvents: 'none' }}>
          <IconUpload size={28} />
          <Stack gap={0}>
            <Text>{t('plugins.dropHint')}</Text>
            <Text size="xs" c="dimmed">
              {t('plugins.dropFormat')}
            </Text>
          </Stack>
        </Group>
      </Dropzone>
      <DataTable
        query={plugins}
        page={page}
        onPageChange={setPage}
        rowKey={(p) => p.id}
        columns={[
          {
            header: t('common.name'),
            cell: (p) => (
              <Group gap={6} wrap="nowrap">
                <IconPuzzle size={16} />
                <Stack gap={0}>
                  <Text size="sm">{p.name}</Text>
                  <Text size="xs" c="dimmed">
                    {p.fileName} · v{p.version}
                  </Text>
                </Stack>
              </Group>
            ),
          },
          {
            header: t('plugins.provides'),
            cell: (p) => (
              <Group gap={4}>
                {p.factorKeys.map((k) => (
                  <Badge key={`f-${k}`} variant="light">
                    {k}
                  </Badge>
                ))}
                {p.solverKeys.map((k) => (
                  <Badge key={`s-${k}`} variant="light" color="grape">
                    {k}
                  </Badge>
                ))}
              </Group>
            ),
          },
          {
            header: t('common.status'),
            cell: (p) =>
              p.loadError ? (
                <Alert color="red" p={4} title={t('plugins.loadError')}>
                  {p.loadError}
                </Alert>
              ) : (
                <Badge color={p.loaded ? 'green' : 'gray'} variant="light">
                  {p.loaded ? t('plugins.loaded') : t('plugins.notLoaded')}
                </Badge>
              ),
          },
          {
            header: t('common.enabled'),
            width: 100,
            cell: (p) =>
              toggle.isPending && toggle.variables?.id === p.id ? (
                <Loader size="xs" />
              ) : (
                <Switch checked={p.enabled} onChange={() => toggle.mutate(p)} aria-label={t('common.enabled')} />
              ),
          },
        ]}
      />
    </Stack>
  )
}
