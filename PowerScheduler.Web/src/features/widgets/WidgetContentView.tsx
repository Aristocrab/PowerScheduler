import { Box, Table, Text } from '@mantine/core'
import type { WidgetContent } from '@/shared/api/types'

const TONE_COLOUR: Record<string, string | undefined> = {
  good: 'green',
  warning: 'yellow',
  alert: 'azure',
}

/** Draws what a plugin widget returned. A plugin only picks one of these shapes; it cannot send markup. */
export function WidgetContentView({ content }: { content: WidgetContent }) {
  switch (content.kind) {
    case 'stat':
      return (
        <Box>
          <Text size="xs" c="dimmed">
            {content.label}
          </Text>
          <Text className="ps-kpi-value" c={TONE_COLOUR[content.tone ?? 'normal']}>
            {content.value}
          </Text>
          {content.hint && (
            <Text size="xs" c="dimmed" mt={4}>
              {content.hint}
            </Text>
          )}
        </Box>
      )

    case 'table':
      return (
        <Table.ScrollContainer minWidth={0}>
          <Table withRowBorders={false} verticalSpacing="xs">
            <Table.Thead>
              <Table.Tr>
                {(content.columns ?? []).map((column, index) => (
                  <Table.Th key={`${column}-${String(index)}`}>{column}</Table.Th>
                ))}
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {(content.rows ?? []).map((row, rowIndex) => (
                <Table.Tr key={rowIndex}>
                  {row.map((cell, cellIndex) => (
                    <Table.Td key={cellIndex}>{cell}</Table.Td>
                  ))}
                </Table.Tr>
              ))}
            </Table.Tbody>
          </Table>
        </Table.ScrollContainer>
      )

    case 'bars': {
      const bars = content.bars ?? []
      const max = Math.max(...bars.map((bar) => bar.value), 0)
      return (
        <Box className="ps-widget-bars">
          {bars.map((bar, index) => (
            <div key={`${bar.label}-${String(index)}`} className="ps-widget-bar">
              <Text size="sm" truncate>
                {bar.label}
              </Text>
              <div className="ps-widget-bar-track">
                <div className="ps-widget-bar-fill" style={{ width: `${max > 0 ? Math.max(0, (bar.value / max) * 100) : 0}%` }} />
              </div>
              <Text size="sm" className="ps-mono">
                {bar.value}
                {content.unit ? ` ${content.unit}` : ''}
              </Text>
            </div>
          ))}
        </Box>
      )
    }

    case 'text':
      return (
        <Box>
          {content.text && (
            <Text size="sm" style={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>
              {content.text}
            </Text>
          )}
          {(content.items ?? []).length > 0 && (
            <ul className="ps-widget-list">
              {(content.items ?? []).map((item, index) => (
                <li key={index}>
                  <Text size="sm" component="span">
                    {item}
                  </Text>
                </li>
              ))}
            </ul>
          )}
        </Box>
      )

    default:
      return null
  }
}
