import { Card, Center, Loader, Text } from '@mantine/core'
import { useTranslation } from 'react-i18next'
import type { WidgetDescriptor } from '@/shared/api/types'
import { localName } from '@/shared/i18n/localName'
import { useWidgetData } from './api'
import { WidgetContentView } from './WidgetContentView'

/** A widget a plugin provides. A widget that fails shows a short notice and never affects the rest of the page. */
export function PluginWidgetCard({ widget }: { widget: WidgetDescriptor }) {
  const { t, i18n } = useTranslation()
  const data = useWidgetData(widget.key, i18n.language, true)

  return (
    <Card withBorder p="md">
      <Text className="ps-heading" mb="xs">
        {localName(widget.title, i18n.language)}
      </Text>
      {data.isPending ? (
        <Center py="md">
          <Loader size="sm" />
        </Center>
      ) : data.isError || data.data?.status !== 'ok' || !data.data.content ? (
        <Text size="sm" c="dimmed">
          {t('widgets.unavailable')}
        </Text>
      ) : (
        <WidgetContentView content={data.data.content} />
      )}
    </Card>
  )
}
