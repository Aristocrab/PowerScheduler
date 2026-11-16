import { useMediaQuery } from '@mantine/hooks'
import { Alert, Group, Loader, Stack, Switch, Table, Text } from '@mantine/core'
import { Dropzone } from '@mantine/dropzone'
import { IconPuzzle, IconUpload } from '@tabler/icons-react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { api } from '@/shared/api/http'
import type { PagedResult, Plugin } from '@/shared/api/types'
import { localName } from '@/shared/i18n/localName'
import { CreateWithAi } from '@/features/chat/CreateWithAi'
import { useCanCreateWithAi } from '@/features/chat/useCanCreateWithAi'
import { DataTable } from '@/shared/ui/DataTable'
import { notifyError, notifyPluginState, notifySaved } from '@/shared/ui/mutations'
import { PageHeader } from '@/shared/ui/PageHeader'
import { PAGE_SIZE, usePageParam } from '@/shared/ui/paging'
import { StatusText } from '@/shared/ui/StatusText'
import { PluginLink } from './PluginLink'

export function PluginsPage() {
  const { t, i18n } = useTranslation()
  const isMobile = useMediaQuery('(max-width: 48em)') ?? false
  const canCreateWithAi = useCanCreateWithAi()
  const client = useQueryClient()
  const [page, setPage] = usePageParam()
  const plugins = useQuery({
    queryKey: ['plugins', page],
    queryFn: () => api.get<PagedResult<Plugin>>('/api/Plugins', { page, pageSize: PAGE_SIZE }),
  })
  // Switching a plugin on or off changes factors, algorithms and the schedules built from them at once.
  const refresh = () =>
    Promise.all(
      ['plugins', 'factors', 'algorithms', 'calculations', 'overview'].map((key) =>
        client.invalidateQueries({ queryKey: [key] }),
      ),
    )

  const toggle = useMutation({
    mutationFn: (plugin: Plugin) => api.post<Plugin>(`/api/Plugins/${plugin.id}/${plugin.enabled ? 'disable' : 'enable'}`),
    onSuccess: async (plugin) => {
      notifyPluginState(localName(plugin.name, i18n.language), plugin.enabled)
      await refresh()
    },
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
            <Text>{t(isMobile ? 'plugins.dropHintMobile' : 'plugins.dropHint')}</Text>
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
                <PluginLink id={p.id} name={p.name} />
              </Group>
            ),
          },
          {
            header: t('plugins.source'),
            hideOnMobile: true,
            cell: (p) => (
              <Text size="xs" c="dimmed" className="ps-mono">
                {p.isBuiltIn ? t('plugins.builtIn') : `${p.fileName} · v${p.version}`}
              </Text>
            ),
          },
          {
            header: t('plugins.provides'),
            hideOnMobile: true,
            cell: (p) => (
              <Text size="xs" c="dimmed" className="ps-mono">
                {[...p.factorKeys, ...p.solverKeys].join(', ')}
              </Text>
            ),
          },
          {
            header: t('common.status'),
            hideOnMobile: true,
            cell: (p) =>
              p.loadError ? (
                <Alert color="red" p={4} title={t('plugins.loadError')}>
                  {p.loadError}
                </Alert>
              ) : (
                <StatusText color={p.loaded ? 'green' : 'gray'}>
                  {p.loaded ? t('plugins.loaded') : t('plugins.notLoaded')}
                </StatusText>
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
        appendRow={
          canCreateWithAi ? (
            <Table.Tr key="create-plugin-with-ai">
              <Table.Td>
                <CreateWithAi kind="plugin" inTable />
              </Table.Td>
              <Table.Td />
              <Table.Td />
              <Table.Td />
              <Table.Td />
            </Table.Tr>
          ) : null
        }
      />
    </Stack>
  )
}
