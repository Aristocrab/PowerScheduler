import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/shared/api/http'
import { PAGE_SIZE } from '@/shared/ui/paging'
import type { ConsumerPriority, ConsumerQueue, GridSector, PagedResult, Region, RegionDetails } from '@/shared/api/types'

export function useRegionList(page: number) {
  return useQuery({
    queryKey: ['regions', 'list', page],
    queryFn: () => api.get<PagedResult<Region>>('/api/Regions', { page, pageSize: PAGE_SIZE }),
  })
}

export function useRegionDetails(id: string) {
  return useQuery({ queryKey: ['regions', 'details', id], queryFn: () => api.get<RegionDetails>(`/api/Regions/${id}`) })
}

export function useQueues(regionId: string) {
  return useQuery({
    queryKey: ['queues', regionId],
    queryFn: async () =>
      (await api.get<PagedResult<ConsumerQueue>>('/api/ConsumerQueues', { regionId, page: 1, pageSize: 100 })).items,
  })
}

export interface RegionInput {
  name: string
  code: string
}
export interface SectorInput {
  name: string
  capacityMw: number
}
export interface QueueInput {
  name: string
  priority: ConsumerPriority
  loadMw: number
  number: number
}

/** Anything under a region (sectors, queues) can change the overview too. */
function useInvalidate() {
  const client = useQueryClient()
  return () =>
    Promise.all([
      client.invalidateQueries({ queryKey: ['regions'] }),
      client.invalidateQueries({ queryKey: ['queues'] }),
      client.invalidateQueries({ queryKey: ['overview'] }),
    ])
}

export function useSaveRegion(id?: string) {
  const invalidate = useInvalidate()
  return useMutation({
    mutationFn: (input: RegionInput) =>
      id ? api.put<Region>(`/api/Regions/${id}`, input) : api.post<Region>('/api/Regions', input),
    onSuccess: invalidate,
  })
}

export function useDeleteRegion() {
  const invalidate = useInvalidate()
  return useMutation({ mutationFn: (id: string) => api.delete(`/api/Regions/${id}`), onSuccess: invalidate })
}

export function useSaveSector(regionId: string, id?: string) {
  const invalidate = useInvalidate()
  return useMutation({
    mutationFn: (input: SectorInput) =>
      id
        ? api.put<GridSector>(`/api/GridSectors/${id}`, input)
        : api.post<GridSector>('/api/GridSectors', { regionId, ...input }),
    onSuccess: invalidate,
  })
}

export function useDeleteSector() {
  const invalidate = useInvalidate()
  return useMutation({ mutationFn: (id: string) => api.delete(`/api/GridSectors/${id}`), onSuccess: invalidate })
}

export function useSaveQueue(gridSectorId: string, id?: string) {
  const invalidate = useInvalidate()
  return useMutation({
    mutationFn: (input: QueueInput) =>
      id
        ? api.put<ConsumerQueue>(`/api/ConsumerQueues/${id}`, {
            name: input.name,
            priority: input.priority,
            loadMw: input.loadMw,
          })
        : api.post<ConsumerQueue>('/api/ConsumerQueues', { gridSectorId, ...input }),
    onSuccess: invalidate,
  })
}

export function useDeleteQueue() {
  const invalidate = useInvalidate()
  return useMutation({ mutationFn: (id: string) => api.delete(`/api/ConsumerQueues/${id}`), onSuccess: invalidate })
}
