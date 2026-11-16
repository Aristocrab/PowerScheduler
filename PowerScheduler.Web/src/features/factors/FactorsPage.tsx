import { Button, Group, NumberInput, Stack, Switch, Table, Text } from '@mantine/core'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { CreateWithAi } from '@/features/chat/CreateWithAi'
import { useCanCreateWithAi } from '@/features/chat/useCanCreateWithAi'
import { PluginSource } from '@/features/plugins/PluginLink'
import { api } from '@/shared/api/http'
import type { Factor, PagedResult } from '@/shared/api/types'
import { localName } from '@/shared/i18n/localName'
import { DataTable } from '@/shared/ui/DataTable'
import { notifyError, notifySaved } from '@/shared/ui/mutations'
import { PageHeader } from '@/shared/ui/PageHeader'
import { PAGE_SIZE, usePageParam } from '@/shared/ui/paging'

export function FactorsPage() {
  const { t, i18n } = useTranslation()
  const canCreateWithAi = useCanCreateWithAi()
  const [page, setPage] = usePageParam()
  const factors = useQuery({
    queryKey: ['factors', page],
    queryFn: () => api.get<PagedResult<Factor>>('/api/Factors', { page, pageSize: PAGE_SIZE }),
  })

  return (
    <>
      <PageHeader title={t('nav.factors')} />
      <DataTable
        query={factors}
        page={page}
        onPageChange={setPage}
        rowKey={(f) => f.id}
        columns={[
          {
            header: t('common.name'),
            cell: (f) => (
              <Stack gap={0}>
                <Text size="sm">{localName(f.name, i18n.language)}</Text>
                <Text size="xs" c="dimmed" className="ps-mono">
                  {f.key}
                </Text>
              </Stack>
            ),
          },
          { header: t('plugins.source'), hideOnMobile: true, cell: (f) => <PluginSource plugin={f.plugin} /> },
          {
            header: t('factors.weight'),
            width: 320,
            cell: (f) => <WeightEditor key={`${f.id}-${f.weight.updatedAt}-${String(f.plugin?.enabled)}`} factor={f} />,
          },
        ]}
        appendRow={
          canCreateWithAi ? (
            <Table.Tr key="create-factor-with-ai">
              <Table.Td>
                <CreateWithAi kind="factor" inTable />
              </Table.Td>
              <Table.Td />
              <Table.Td />
            </Table.Tr>
          ) : null
        }
      />
    </>
  )
}

function WeightEditor({ factor }: { factor: Factor }) {
  const { t } = useTranslation()
  const client = useQueryClient()
  const [value, setValue] = useState(Number(factor.weight.value))
  const [enabled, setEnabled] = useState(factor.weight.enabled)
  // A factor of a switched-off plugin does not take part, whatever its own switch says.
  const offByPlugin = factor.plugin?.enabled === false
  const save = useMutation({
    mutationFn: () => api.put<Factor>(`/api/Factors/${factor.id}/weight`, { weight: value, enabled }),
    onSuccess: async () => {
      notifySaved()
      await client.invalidateQueries({ queryKey: ['factors'] })
    },
    onError: notifyError,
  })
  const dirty = value !== Number(factor.weight.value) || enabled !== factor.weight.enabled

  return (
    <Stack gap={4}>
      <Group gap="md" wrap="nowrap">
        <NumberInput
          value={value}
          onChange={(v) => setValue(typeof v === 'number' ? v : 0)}
          min={0}
          max={1}
          step={0.05}
          decimalScale={2}
          fixedDecimalScale
          disabled={!enabled || offByPlugin}
          aria-label={t('factors.weight')}
          w={110}
        />
        <Switch
          checked={enabled}
          onChange={(e) => setEnabled(e.currentTarget.checked)}
          disabled={offByPlugin}
          aria-label={t('common.enabled')}
        />
        <Button size="xs" disabled={!dirty || offByPlugin} loading={save.isPending} onClick={() => save.mutate()}>
          {t('common.save')}
        </Button>
      </Group>
      {offByPlugin && (
        <Text size="xs" c="dimmed">
          {t('factors.offByPlugin')}
        </Text>
      )}
    </Stack>
  )
}
