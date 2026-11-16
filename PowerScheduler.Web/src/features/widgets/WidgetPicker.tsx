import { Button, Popover, Stack, Switch, Text } from '@mantine/core'
import { IconLayoutDashboard } from '@tabler/icons-react'
import { useTranslation } from 'react-i18next'
import { useHiddenWidgets } from './hiddenWidgets'

export interface PickerItem {
  key: string
  label: string
  /** The plugin it comes from; empty for the widgets that ship with the site. */
  source?: string
}

/** One switch per widget. The choice is kept in this browser only. */
export function WidgetPicker({ items }: { items: PickerItem[] }) {
  const { t } = useTranslation()
  const hidden = useHiddenWidgets((state) => state.hidden)
  const setVisible = useHiddenWidgets((state) => state.setVisible)

  return (
    <Popover position="bottom-end" width={300} shadow="md" withArrow={false}>
      <Popover.Target>
        <Button variant="default" size="xs" leftSection={<IconLayoutDashboard size={16} />}>
          {t('widgets.button')}
        </Button>
      </Popover.Target>
      <Popover.Dropdown>
        <Stack gap="sm">
          {items.map((item) => (
            <Switch
              key={item.key}
              checked={!hidden.includes(item.key)}
              onChange={(event) => setVisible(item.key, event.currentTarget.checked)}
              label={
                <>
                  <Text size="sm" component="span">
                    {item.label}
                  </Text>
                  {item.source && (
                    <Text size="xs" c="dimmed" component="span" display="block">
                      {item.source}
                    </Text>
                  )}
                </>
              }
            />
          ))}
        </Stack>
      </Popover.Dropdown>
    </Popover>
  )
}
