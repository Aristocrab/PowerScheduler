import { Alert, Group, Loader, Modal, Stack, Text } from '@mantine/core'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { localName } from '@/shared/i18n/localName'
import { formatDateTime } from '@/shared/time'
import { StatusText } from '@/shared/ui/StatusText'
import { usePlugin } from './api'

function Row({ label, children }: { label: string; children: ReactNode }) {
  return (
    <Group justify="space-between" align="flex-start" wrap="nowrap">
      <Text size="sm" c="dimmed">
        {label}
      </Text>
      <Text size="sm" ta="right" style={{ overflowWrap: 'anywhere' }}>
        {children}
      </Text>
    </Group>
  )
}

/** The same plugin card is opened from the Plugins, Factors and Algorithms pages. */
export function PluginInfoModal({ id, onClose }: { id: string; onClose: () => void }) {
  const { t, i18n } = useTranslation()
  const plugin = usePlugin(id)
  const data = plugin.data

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
        </Stack>
      )}
    </Modal>
  )
}
