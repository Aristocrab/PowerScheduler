import { Alert, Button, Center, Loader } from '@mantine/core'
import type { UseQueryResult } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'

interface Props<T> {
  query: UseQueryResult<T>
  children: (data: T) => ReactNode
}

/** Renders loading / error states for a query and the children once data is there. */
export function QueryState<T>({ query, children }: Props<T>) {
  const { t } = useTranslation()
  if (query.isPending) {
    return (
      <Center py="xl">
        <Loader size="sm" />
      </Center>
    )
  }
  if (query.isError) {
    return (
      <Alert color="red" title={t('common.error')}>
        <Button variant="light" size="xs" onClick={() => void query.refetch()}>
          {t('common.retry')}
        </Button>
      </Alert>
    )
  }
  return <>{children(query.data)}</>
}
