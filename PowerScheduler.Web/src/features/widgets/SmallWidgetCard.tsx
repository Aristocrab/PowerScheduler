import { Card, Center, Loader, Text } from '@mantine/core'
import { useTranslation } from 'react-i18next'
import { KpiCard } from '@/features/dashboard/components/KpiCard'
import type { WidgetDescriptor } from '@/shared/api/types'
import { localName } from '@/shared/i18n/localName'
import { useWidgetData } from './api'
import { toneColour } from './tone'
import { WidgetContentView } from './WidgetContentView'

/**
 * A plugin widget that asked for the small size: it takes its place in the row of key figures and looks like them. A
 * widget that is not a single value (or fails) still gets a card of the same size, with its title.
 */
export function SmallWidgetCard({ widget }: { widget: WidgetDescriptor }) {
  const { t, i18n } = useTranslation()
  const data = useWidgetData(widget.key, i18n.language, true)
  const title = localName(widget.title, i18n.language)

  if (data.isPending) {
    return (
      <Card withBorder p="md" miw={96}>
        <Text size="xs" c="dimmed">
          {title}
        </Text>
        <Center py="xs">
          <Loader size="xs" />
        </Center>
      </Card>
    )
  }

  const content = data.data?.status === 'ok' ? data.data.content : null
  if (content?.kind === 'stat') {
    return <KpiCard label={content.label || title} value={content.value ?? ''} hint={content.hint} colour={toneColour(content.tone)} />
  }

  return (
    <Card withBorder p="md" miw={96}>
      <Text size="xs" c="dimmed" mb={4}>
        {title}
      </Text>
      {content ? (
        <WidgetContentView content={content} />
      ) : (
        <Text size="sm" c="dimmed">
          {t('widgets.unavailable')}
        </Text>
      )}
    </Card>
  )
}
