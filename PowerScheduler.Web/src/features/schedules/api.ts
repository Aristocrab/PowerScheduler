import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { POLL_INTERVAL_MS } from '@/shared/api/queryClient'
import { api } from '@/shared/api/http'
import type { PagedResult, Schedule, ScheduleDetails } from '@/shared/api/types'

// Schedules are built by the generator; the UI reads them and can ask the generator to run now.

/** The daily schedules of one region, newest first (one per day, so a hundred covers months). */
export function useRegionSchedules(regionId: string) {
  return useQuery({
    queryKey: ['schedules', 'region', regionId],
    queryFn: async () =>
      (await api.get<PagedResult<Schedule>>('/api/Schedules', { regionId, page: 1, pageSize: 100 })).items,
    refetchInterval: POLL_INTERVAL_MS,
  })
}

export function useSchedule(id: string | null) {
  return useQuery({
    queryKey: ['schedules', 'details', id],
    queryFn: () => api.get<ScheduleDetails>(`/api/Schedules/${id}`),
    enabled: id !== null,
    refetchInterval: POLL_INTERVAL_MS,
  })
}

/** The same request the system makes every day at the configured time. */
export function useGenerateSchedules() {
  const client = useQueryClient()
  const refresh = () =>
    Promise.all(
      ['calculations', 'schedules', 'overview'].map((key) => client.invalidateQueries({ queryKey: [key] })),
    )
  return useMutation({
    mutationFn: () => api.post<{ queuedRuns: number }>('/api/Schedules/generate'),
    onSuccess: async () => {
      await refresh()
      // Runs finish in the background; look again shortly for the schedules they produced.
      window.setTimeout(() => void refresh(), 3_000)
    },
  })
}
