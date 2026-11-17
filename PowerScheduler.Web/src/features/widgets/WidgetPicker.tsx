import { Box, Button, Card, Collapse, SimpleGrid, Switch, Text } from '@mantine/core'
import { IconLayoutDashboard } from '@tabler/icons-react'
import { useTranslation } from 'react-i18next'
import { useHiddenWidgets } from './hiddenWidgets'

export interface PickerItem {
  key: string
  label: string
  /** The plugin it comes from; empty for the widgets that ship with the site. */
  source?: string
}

export function WidgetPickerButton({ opened, onToggle }: { opened: boolean; onToggle: () => void }) {
  const { t } = useTranslation()
  return (
    <Button variant="default" size="xs" leftSection={<IconLayoutDashboard size={16} />} aria-expanded={opened} onClick={onToggle}>
      {t('widgets.button')}
    </Button>
  )
}

/**
 * One switch per widget, in a panel that is part of the page (it pushes the content down) rather than a floating
 * layer, so opening and closing it as often as you like cannot misplace anything. The choice is kept in this browser.
 */
export function WidgetPickerPanel({ items, opened }: { items: PickerItem[]; opened: boolean }) {
  const hidden = useHiddenWidgets((state) => state.hidden)
  const setVisible = useHiddenWidgets((state) => state.setVisible)

  return (
    <Collapse expanded={opened}>
      {/* the space above the card is padding inside the animated block: a margin would jump when it ends */}
      <Box pt="xs">
      <Card p="md">
        <SimpleGrid cols={{ base: 1, sm: 2, lg: 3 }} spacing="xs" verticalSpacing="xs">
          {items.map((item) => (
            <Switch
              key={item.key}
              checked={!hidden.includes(item.key)}
              onChange={(event) => setVisible(item.key, event.currentTarget.checked)}
              label={
                <Text size="sm">
                  {item.label}
                  {item.source && (
                    <Text span c="dimmed" inherit>
                      {' '}
                      {item.source}
                    </Text>
                  )}
                </Text>
              }
            />
          ))}
        </SimpleGrid>
      </Card>
      </Box>
    </Collapse>
  )
}
