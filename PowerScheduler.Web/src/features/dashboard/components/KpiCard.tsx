import { Card, Text } from '@mantine/core'

interface Props {
  label: string
  value: string | number
  /** A line under the value. */
  hint?: string | null
  /** A Mantine colour for the value. */
  colour?: string
}

/**
 * One key figure: a small caption, the value large, and an optional hint. The cards in a row share one height; the
 * number sits at the bottom so the numbers line up whatever the length of the caption above them.
 */
export function KpiCard({ label, value, hint, colour }: Props) {
  return (
    <Card withBorder p="md" miw={96} style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 8 }}>
      <Text size="xs" c="dimmed">
        {label}
      </Text>
      <div>
        <Text className="ps-kpi-value" c={colour}>
          {value}
        </Text>
        {hint && (
          <Text size="xs" c="dimmed" mt={4}>
            {hint}
          </Text>
        )}
      </div>
    </Card>
  )
}
