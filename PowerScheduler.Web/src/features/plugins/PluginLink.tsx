import { Anchor, Text } from '@mantine/core'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { LocalizedName, PluginRef } from '@/shared/api/types'
import { localName } from '@/shared/i18n/localName'
import { PluginInfoModal } from './PluginInfoModal'

/**
 * Where a factor or an algorithm comes from: a built-in one just says so, an external one shows its
 * plugin name as a link that opens the plugin card.
 */
export function PluginSource({ plugin }: { plugin?: PluginRef | null }) {
  const { t } = useTranslation()
  if (!plugin || plugin.isBuiltIn) {
    return (
      <Text size="sm" c="dimmed">
        {t('plugins.builtIn')}
      </Text>
    )
  }
  return <PluginLink id={plugin.id} name={plugin.name} />
}

export function PluginLink({ id, name }: { id: string; name: LocalizedName }) {
  const { i18n } = useTranslation()
  const [opened, setOpened] = useState(false)
  return (
    <>
      <Anchor component="button" type="button" size="sm" ta="left" onClick={() => setOpened(true)}>
        {localName(name, i18n.language)}
      </Anchor>
      {opened && <PluginInfoModal id={id} onClose={() => setOpened(false)} />}
    </>
  )
}
