import { Badge, Button, Group, Slider, Stack, Switch, Text } from '@mantine/core'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { api } from '@/shared/api/http'
import type { Factor, PagedResult } from '@/shared/api/types'
import { DataTable } from '@/shared/ui/DataTable'
import { PAGE_SIZE, usePageParam } from '@/shared/ui/paging'
import { notifyError, notifySaved } from '@/shared/ui/mutations'
import { PageHeader } from '@/shared/ui/PageHeader'

export function FactorsPage() {
  const { t } = useTranslation()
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
                <Text size="sm">{f.displayName}</Text>
                <Badge variant="outline" size="xs" w="fit-content">
                  {f.key}
                </Badge>
              </Stack>
            ),
          },
          { header: t('factors.weight'), width: '45%', cell: (f) => <WeightEditor key={`${f.id}-${f.weight.updatedAt}`} factor={f} /> },
        ]}
      />
    </>
  )
}

function WeightEditor({ factor }: { factor: Factor }) {
  const { t } = useTranslation()
  const client = useQueryClient()
  const [value, setValue] = useState(Number(factor.weight.value))
  const [enabled, setEnabled] = useState(factor.weight.enabled)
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
    <Group gap="md" wrap="nowrap">
      <Slider value={value} onChange={setValue} min={0} max={1} step={0.05} flex={1} disabled={!enabled} label={(v) => v.toFixed(2)} />
      <Text size="sm" ff="monospace" w={36}>
        {value.toFixed(2)}
      </Text>
      <Switch checked={enabled} onChange={(e) => setEnabled(e.currentTarget.checked)} aria-label={t('common.enabled')} />
      <Button size="xs" disabled={!dirty} loading={save.isPending} onClick={() => save.mutate()}>
        {t('common.save')}
      </Button>
    </Group>
  )
}
