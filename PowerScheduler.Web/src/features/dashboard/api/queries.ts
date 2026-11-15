import { useQuery } from '@tanstack/react-query'
import { api } from '@/shared/api/http'
import { POLL_INTERVAL_MS } from '@/shared/api/queryClient'
import type { Overview, PagedResult, RegionMap } from '@/shared/api/types'

export function useOverview() {
  return useQuery({
    queryKey: ['overview'],
    queryFn: () => api.get<Overview>('/api/Overview'),
    refetchInterval: POLL_INTERVAL_MS,
  })
}

export function useRegionMaps() {
  return useQuery({
    queryKey: ['overview', 'map'],
    queryFn: async () => (await api.get<PagedResult<RegionMap>>('/api/Overview/map', { page: 1, pageSize: 100 })).items,
    refetchInterval: POLL_INTERVAL_MS,
  })
}
