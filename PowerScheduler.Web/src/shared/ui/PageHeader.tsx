import { Group, Title } from '@mantine/core'
import type { ReactNode } from 'react'

export function PageHeader({ title, actions }: { title: string; actions?: ReactNode }) {
  return (
    <Group justify="space-between" mb="md">
      <Title order={2} fw={300}>
        {title}
      </Title>
      <Group gap="xs">{actions}</Group>
    </Group>
  )
}
