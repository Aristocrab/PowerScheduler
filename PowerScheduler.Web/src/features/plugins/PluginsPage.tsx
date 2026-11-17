import { useMediaQuery } from '@mantine/hooks'
import { useEffect, useState } from 'react'
import { Group, Loader, Stack, Switch, Table, Text } from '@mantine/core'
import { Dropzone } from '@mantine/dropzone'
import { IconPuzzle, IconUpload } from '@tabler/icons-react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { TFunction } from 'i18next'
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
import { PluginLink } from './PluginLink'

/** True while a file is being dragged anywhere over the window, so the drop area can light up before it is reached. */
function useFileDragging(): boolean {
  const [dragging, setDragging] = useState(false)
  useEffect(() => {
    let depth = 0
    const hasFiles = (event: DragEvent) => event.dataTransfer?.types.includes('Files') ?? false
    const enter = (event: DragEvent) => {
      if (!hasFiles(event)) return
      depth += 1
      setDragging(true)
    }
    const leave = (event: DragEvent) => {
      if (!hasFiles(event)) return
      depth = Math.max(0, depth - 1)
      if (depth === 0) setDragging(false)
    }
    const end = () => {
      depth = 0
      setDragging(false)
    }
    window.addEventListener('dragenter', enter)
    window.addEventListener('dragleave', leave)
    window.addEventListener('drop', end)
    window.addEventListener('dragend', end)
    return () => {
      window.removeEventListener('dragenter', enter)
      window.removeEventListener('dragleave', leave)
      window.removeEventListener('drop', end)
      window.removeEventListener('dragend', end)
    }
  }, [])
  return dragging
}

/** "Widget, algorithm (2)": what a plugin adds, the count in brackets when there is more than one. */
function provides(plugin: Plugin, t: TFunction): string {
  const parts = [
    [plugin.factorKeys.length, t('plugins.providesFactor')],
    [plugin.solverKeys.length, t('plugins.providesAlgorithm')],
    [plugin.widgetCount, t('plugins.providesWidget')],
  ] as const
  const text = parts
    .filter(([count]) => count > 0)
    .map(([count, name]) => (count > 1 ? `${name} (${count})` : name))
    .join(', ')
  return text ? text.charAt(0).toUpperCase() + text.slice(1) : '—'
}

export function PluginsPage() {
  const fileDragging = useFileDragging()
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
        className="ps-dropzone"
        data-dragging={fileDragging || undefined}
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
              <Stack gap={0}>
                <Group gap={6} wrap="nowrap">
                  <IconPuzzle size={16} />
                  <PluginLink id={p.id} name={p.name} />
                </Group>
                <Text size="xs" c="dimmed" className="ps-mono">
                  {p.isBuiltIn ? t('plugins.builtIn') : p.fileName}
                </Text>
              </Stack>
            ),
          },
          {
            header: t('plugins.provides'),
            cell: (p) => <Text size="sm">{provides(p, t)}</Text>,
          },
          {
            header: t('common.enabled'),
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
            </Table.Tr>
          ) : null
        }
      />
    </Stack>
  )
}
