import { Stack, Text, Title } from '@mantine/core'
import { useTranslation } from 'react-i18next'

export function StubPage({ titleKey }: { titleKey: string }) {
  const { t } = useTranslation()
  return (
    <Stack>
      <Title order={2}>{t(titleKey)}</Title>
      <Text c="dimmed">{t('stub.soon')}</Text>
    </Stack>
  )
}
