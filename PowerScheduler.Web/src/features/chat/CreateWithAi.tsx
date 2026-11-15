import { Button } from '@mantine/core'
import { useTranslation } from 'react-i18next'
import { isAdmin, useSession } from '@/shared/auth/session'
import { useChatStore } from './chatStore'
import { useChatAvailable } from './useChatAvailable'

export type CreatableKind = 'factor' | 'solver' | 'plugin'

/**
 * The last line under the factors, algorithms and plugins: offers to have the AI write a new one. It opens the
 * chat with "Створи чинник " already typed. Only shown when the AI is configured, and only to admins, who are
 * the only ones the chat lets create plugins.
 */
export function CreateWithAi({ kind }: { kind: CreatableKind }) {
  const { t } = useTranslation()
  const available = useChatAvailable()
  const admin = isAdmin(useSession((s) => s.role))
  const openWith = useChatStore((s) => s.openWith)

  if (!available || !admin) return null

  return (
    <Button variant="subtle" size="compact-sm" mt="sm" onClick={() => openWith(t(`chat.createPhrase.${kind}`))}>
      {t(`chat.createWithAi.${kind}`)}
    </Button>
  )
}
