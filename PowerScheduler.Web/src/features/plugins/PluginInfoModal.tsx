import { Alert, Button, Group, Loader, Modal, Stack, Text } from '@mantine/core'
import { modals } from '@mantine/modals'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { localName } from '@/shared/i18n/localName'
import { formatDateTime } from '@/shared/time'
import { isAdmin, useSession } from '@/shared/auth/session'
import { api } from '@/shared/api/http'
import { StatusText } from '@/shared/ui/StatusText'
import { notifyDeleted, notifyError } from '@/shared/ui/mutations'
import { usePlugin } from './api'

function Row({ label, children }: { label: string; children: ReactNode }) {
  return (
    <Group justify="space-between" align="flex-start" wrap="nowrap">
      <Text size="sm" c="dimmed">
        {label}
      </Text>
      <Text component="div" size="sm" ta="right" style={{ overflowWrap: 'anywhere' }}>
        {children}
      </Text>
    </Group>
  )
}

/** The same plugin card is opened from the Plugins, Factors and Algorithms pages. */
export function PluginInfoModal({ id, onClose }: { id: string; onClose: () => void }) {
  const { t, i18n } = useTranslation()
  const role = useSession((state) => state.role)
  const client = useQueryClient()
  const plugin = usePlugin(id)
  const data = plugin.data
  const download = useMutation({
    mutationFn: () => api.download(`/api/Plugins/${id}/download`),
    onSuccess: (blob) => {
      const url = URL.createObjectURL(blob)
      const anchor = document.createElement('a')
      anchor.href = url
      anchor.download = data?.fileName ?? 'plugin.dll'
      anchor.click()
      window.setTimeout(() => URL.revokeObjectURL(url), 1000)
    },
    onError: notifyError,
  })
  const removePlugin = useMutation({
    mutationFn: () => api.delete(`/api/Plugins/${id}`),
    onSuccess: async () => {
      notifyDeleted()
      await Promise.all(
        ['plugins', 'factors', 'algorithms', 'calculations', 'schedules', 'overview'].map((key) =>
          client.invalidateQueries({ queryKey: [key] }),
        ),
      )
      onClose()
    },
    onError: notifyError,
  })

  const confirmRemove = () =>
    data &&
    modals.openConfirmModal({
      title: t('plugins.deleteTitle'),
      children: <Text size="sm">{t('plugins.deleteConfirm', { name: localName(data.name, i18n.language) })}</Text>,
      labels: { confirm: t('common.delete'), cancel: t('common.cancel') },
      confirmProps: { color: 'red' },
      onConfirm: () => removePlugin.mutate(),
    })

  return (
    <Modal opened onClose={onClose} title={data ? localName(data.name, i18n.language) : t('plugins.info')}>
      {plugin.isPending && <Loader size="sm" />}
      {plugin.isError && <Alert color="red">{t('common.error')}</Alert>}
      {data && (
        <Stack gap="sm">
          <Row label={t('plugins.version')}>{data.version}</Row>
          <Row label={t('plugins.source')}>{data.isBuiltIn ? t('plugins.builtIn') : data.fileName}</Row>
          <Row label={t('common.status')}>
            {data.loadError ? (
              <StatusText color="red">{t('plugins.loadError')}</StatusText>
            ) : !data.enabled ? (
              <StatusText>{t('common.disabled')}</StatusText>
            ) : (
              <StatusText color={data.loaded ? 'green' : 'gray'}>
                {data.loaded ? t('plugins.loaded') : t('plugins.notLoaded')}
              </StatusText>
            )}
          </Row>
          {data.loadError && <Alert color="red">{data.loadError}</Alert>}
          <Row label={t('plugins.factors')}>
            <span className="ps-mono">{data.factorKeys.length > 0 ? data.factorKeys.join(', ') : '—'}</span>
          </Row>
          <Row label={t('plugins.algorithms')}>
            <span className="ps-mono">{data.solverKeys.length > 0 ? data.solverKeys.join(', ') : '—'}</span>
          </Row>
          <Row label={t('plugins.added')}>{formatDateTime(data.createdAt, i18n.language)}</Row>
          {!data.isBuiltIn && (
            <Row label={t('plugins.download')}>
              <Button variant="transparent" size="compact-sm" p={0} loading={download.isPending} onClick={() => download.mutate()}>
                {data.fileName}
              </Button>
            </Row>
          )}
          {!data.isBuiltIn && isAdmin(role) && (
            <Group justify="flex-end">
              <Button color="red" variant="light" loading={removePlugin.isPending} onClick={confirmRemove}>
                {t('common.delete')}
              </Button>
            </Group>
          )}
        </Stack>
      )}
    </Modal>
  )
}
