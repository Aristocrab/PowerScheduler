import { useQuery } from '@tanstack/react-query'
import { api } from '@/shared/api/http'
import type { PagedResult, Region } from '@/shared/api/types'

export function useRegions() {
  return useQuery({
    queryKey: ['regions', 'all'],
    queryFn: async () => (await api.get<PagedResult<Region>>('/api/Regions', { page: 1, pageSize: 100 })).items,
    staleTime: 60_000,
  })
}

export function useRegionNames(): (id: string | null | undefined) => string {
  const regions = useRegions()
  return (id) => (id ? (regions.data?.find((r) => r.id === id)?.name ?? '—') : '—')
}
