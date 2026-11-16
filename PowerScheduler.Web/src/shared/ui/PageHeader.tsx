import { Group, Title } from '@mantine/core'
import type { ReactNode } from 'react'

export function PageHeader({ title, actions }: { title: string; actions?: ReactNode }) {
  return (
    <Group justify="space-between" mb="md" gap="xs">
      <Title order={2}>
        {title}
      </Title>
      {actions && (
        <Group gap="xs" w={{ base: '100%', sm: 'auto' }}>
          {actions}
        </Group>
      )}
    </Group>
  )
}
