import { Button, Center, Stack, Text, Title } from '@mantine/core'
import { useTranslation } from 'react-i18next'
import { Link, isRouteErrorResponse, useRouteError } from 'react-router'

interface Props {
  code: string
  title: string
  message: string
}

function ErrorView({ code, title, message }: Props) {
  const { t } = useTranslation()
  return (
    <Center py={80}>
      <Stack align="center" gap="xs">
        <Text fz={64} fw={800} c="dimmed" lh={1}>
          {code}
        </Text>
        <Title order={3}>{title}</Title>
        <Text c="dimmed" ta="center" maw={420}>
          {message}
        </Text>
        <Button component={Link} to="/" variant="light" mt="sm">
          {t('errors.goHome')}
        </Button>
      </Stack>
    </Center>
  )
}

export function ForbiddenPage() {
  const { t } = useTranslation()
  return <ErrorView code="403" title={t('errors.forbiddenTitle')} message={t('auth.forbidden')} />
}

export function NotFoundPage() {
  const { t } = useTranslation()
  return <ErrorView code="404" title={t('errors.notFoundTitle')} message={t('errors.notFound')} />
}

/** Route-level error boundary: unknown URLs and render crashes. */
export function RouteErrorPage() {
  const { t } = useTranslation()
  const error = useRouteError()
  if (isRouteErrorResponse(error) && error.status === 404) return <NotFoundPage />
  return <ErrorView code="500" title={t('errors.unexpectedTitle')} message={t('errors.unexpected')} />
}
