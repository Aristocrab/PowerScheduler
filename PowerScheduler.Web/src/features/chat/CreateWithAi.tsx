import { Button } from '@mantine/core'
import { useTranslation } from 'react-i18next'
import { useChatStore } from './chatStore'
import { useCanCreateWithAi } from './useCanCreateWithAi'

export type CreatableKind = 'factor' | 'solver' | 'plugin'

/**
 * The last line under the factors, algorithms and plugins: offers to have the AI write a new one. It opens the
 * chat with "Створи чинник " already typed. Only shown when the AI is configured, and only to admins, who are
 * the only ones the chat lets create plugins.
 */
export function CreateWithAi({ kind, inTable = false }: { kind: CreatableKind; inTable?: boolean }) {
  const { t } = useTranslation()
  const canCreate = useCanCreateWithAi()
  const openWith = useChatStore((s) => s.openWith)

  if (!canCreate) return null

  return (
    <Button
      variant="transparent"
      size="compact-sm"
      mt={inTable ? 0 : 'sm'}
      p={inTable ? 0 : undefined}
      c="blue"
      fw={400}
      onClick={() => openWith(t(`chat.createPhrase.${kind}`))}
    >
      {t(`chat.createWithAi.${kind}`)}
    </Button>
  )
}
