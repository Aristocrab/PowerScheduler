import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/shared/api/http'
import type { PagedResult, Schedule, ScheduleDetails } from '@/shared/api/types'
import { PAGE_SIZE } from '@/shared/ui/paging'

// Schedules are built by the generator; the UI reads them and can ask the generator to run now.

export function useScheduleList(page: number, regionId: string | null) {
  return useQuery({
    queryKey: ['schedules', 'list', page, regionId],
    queryFn: () => api.get<PagedResult<Schedule>>('/api/Schedules', { page, pageSize: PAGE_SIZE, regionId }),
  })
}

export function useSchedule(id: string) {
  return useQuery({
    queryKey: ['schedules', 'details', id],
    queryFn: () => api.get<ScheduleDetails>(`/api/Schedules/${id}`),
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
