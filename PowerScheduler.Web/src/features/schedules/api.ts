import { useQuery } from '@tanstack/react-query'
import { api } from '@/shared/api/http'
import type { PagedResult, Schedule, ScheduleDetails } from '@/shared/api/types'
import { PAGE_SIZE } from '@/shared/ui/paging'

// Schedules are built by the generator; the UI only reads them.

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
