import { useMediaQuery } from '@mantine/hooks'
import { Group, Pagination, Table, Text, type StyleProp } from '@mantine/core'
import type { UseQueryResult } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import type { PagedResult } from '@/shared/api/types'
import { QueryState } from './QueryState'

export interface Column<T> {
  header: string
  cell: (row: T) => ReactNode
  width?: StyleProp<number | string>
  /** Hide this (secondary) column below the `sm` breakpoint. */
  hideOnMobile?: boolean
}

interface Props<T> {
  query: UseQueryResult<PagedResult<T>>
  columns: Column<T>[]
  rowKey: (row: T) => string
  page: number
  onPageChange: (page: number) => void
  appendRow?: ReactNode
}

export function DataTable<T>({ query, columns, rowKey, page, onPageChange, appendRow }: Props<T>) {
  const { t } = useTranslation()
  const isMobile = useMediaQuery('(max-width: 48em)') ?? false
  return (
    <QueryState query={query}>
      {(data) => {
        // The pager sits on the left, both above and below the table, and only when there is more than one page.
        // Its gap to the table is half of what it was, and the same space is kept on its other side.
        const pager =
          data.totalPages > 1 ? (
            <Group justify="flex-start">
              <Pagination value={page} onChange={onPageChange} total={data.totalPages} size="sm" siblings={isMobile ? 0 : 1} withEdges={!isMobile} />
            </Group>
          ) : null

        return (
          <>
            {pager && <div style={{ margin: 'calc(var(--mantine-spacing-sm) / 2) 0' }}>{pager}</div>}
            {data.items.length === 0 && !appendRow ? (
              <Text c="dimmed" py="xl">
                {t('common.empty')}
              </Text>
            ) : (
              <Table.ScrollContainer minWidth={isMobile ? 0 : 600}>
                <Table highlightOnHover withRowBorders={false} verticalSpacing="sm">
                  <Table.Thead>
                    <Table.Tr>
                      {columns.map((column) => (
                        <Table.Th key={column.header} w={column.width} visibleFrom={column.hideOnMobile ? 'sm' : undefined}>
                          {column.header}
                        </Table.Th>
                      ))}
                    </Table.Tr>
                  </Table.Thead>
                  <Table.Tbody>
                    {data.items.map((row) => (
                      <Table.Tr key={rowKey(row)}>
                        {columns.map((column) => (
                          <Table.Td key={column.header} visibleFrom={column.hideOnMobile ? 'sm' : undefined}>{column.cell(row)}</Table.Td>
                        ))}
                      </Table.Tr>
                    ))}
                    {appendRow}
                  </Table.Tbody>
                </Table>
              </Table.ScrollContainer>
            )}
            {pager && <div style={{ margin: 'calc(var(--mantine-spacing-md) / 2) 0' }}>{pager}</div>}
          </>
        )
      }}
    </QueryState>
  )
}
