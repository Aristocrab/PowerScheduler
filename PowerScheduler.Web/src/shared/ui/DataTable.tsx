import { Center, Group, Pagination, Table, Text } from '@mantine/core'
import type { UseQueryResult } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import type { PagedResult } from '@/shared/api/types'
import { QueryState } from './QueryState'

export interface Column<T> {
  header: string
  cell: (row: T) => ReactNode
  width?: number | string
}

interface Props<T> {
  query: UseQueryResult<PagedResult<T>>
  columns: Column<T>[]
  rowKey: (row: T) => string
  page: number
  onPageChange: (page: number) => void
}

export function DataTable<T>({ query, columns, rowKey, page, onPageChange }: Props<T>) {
  const { t } = useTranslation()
  return (
    <QueryState query={query}>
      {(data) => (
        <>
          {data.items.length === 0 ? (
            <Center py="xl">
              <Text c="dimmed">{t('common.empty')}</Text>
            </Center>
          ) : (
            <Table.ScrollContainer minWidth={600}>
              <Table highlightOnHover verticalSpacing="xs">
                <Table.Thead>
                  <Table.Tr>
                    {columns.map((column) => (
                      <Table.Th key={column.header} w={column.width}>
                        {column.header}
                      </Table.Th>
                    ))}
                  </Table.Tr>
                </Table.Thead>
                <Table.Tbody>
                  {data.items.map((row) => (
                    <Table.Tr key={rowKey(row)}>
                      {columns.map((column) => (
                        <Table.Td key={column.header}>{column.cell(row)}</Table.Td>
                      ))}
                    </Table.Tr>
                  ))}
                </Table.Tbody>
              </Table>
            </Table.ScrollContainer>
          )}
          <Group justify="space-between" mt="sm">
            <Text size="sm" c="dimmed">
              {t('common.total', { count: data.totalCount })}
            </Text>
            {data.totalPages > 1 && <Pagination value={page} onChange={onPageChange} total={data.totalPages} size="sm" />}
          </Group>
        </>
      )}
    </QueryState>
  )
}
