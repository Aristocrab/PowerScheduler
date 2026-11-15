import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/shared/api/http'
import { PAGE_SIZE } from '@/shared/ui/paging'
import type {
  DurationString,
  Iso,
  PagedResult,
  Schedule,
  ScheduleConstraint,
  ScheduleConstraintKind,
  ScheduleDetails,
  ScheduleSlot,
  ScheduleStatus,
} from '@/shared/api/types'

export function useScheduleList(page: number, regionId: string | null, status: ScheduleStatus | null) {
  return useQuery({
    queryKey: ['schedules', 'list', page, regionId, status],
    queryFn: () => api.get<PagedResult<Schedule>>('/api/Schedules', { page, pageSize: PAGE_SIZE, regionId, status }),
  })
}

export function useScheduleOptions() {
  return useQuery({
    queryKey: ['schedules', 'options'],
    queryFn: async () => (await api.get<PagedResult<Schedule>>('/api/Schedules', { page: 1, pageSize: 100 })).items,
  })
}

export function useSchedule(id: string) {
  return useQuery({ queryKey: ['schedules', 'details', id], queryFn: () => api.get<ScheduleDetails>(`/api/Schedules/${id}`) })
}

function useInvalidate() {
  const client = useQueryClient()
  return () =>
    Promise.all([client.invalidateQueries({ queryKey: ['schedules'] }), client.invalidateQueries({ queryKey: ['overview'] })])
}

export interface CreateScheduleInput {
  regionId: string
  name: string
  startsAt: Iso
  endsAt: Iso
}

export function useCreateSchedule() {
  const invalidate = useInvalidate()
  return useMutation({
    mutationFn: (input: CreateScheduleInput) => api.post<Schedule>('/api/Schedules', input),
    onSuccess: invalidate,
  })
}

export function useRenameSchedule(id: string) {
  const invalidate = useInvalidate()
  return useMutation({
    mutationFn: (name: string) => api.put<Schedule>(`/api/Schedules/${id}`, { name }),
    onSuccess: invalidate,
  })
}

export function useDeleteSchedule() {
  const invalidate = useInvalidate()
  return useMutation({ mutationFn: (id: string) => api.delete(`/api/Schedules/${id}`), onSuccess: invalidate })
}

export function usePublishSchedule(id: string) {
  const invalidate = useInvalidate()
  return useMutation({
    mutationFn: () => api.post<ScheduleDetails>(`/api/Schedules/${id}/publish`),
    onSuccess: invalidate,
  })
}

export function useAddSlot(id: string) {
  const invalidate = useInvalidate()
  return useMutation({
    mutationFn: (input: { queueId: string; startsAt: Iso; endsAt: Iso }) =>
      api.post<ScheduleSlot>(`/api/Schedules/${id}/slots`, input),
    onSuccess: invalidate,
  })
}

export function useRemoveSlot(id: string) {
  const invalidate = useInvalidate()
  return useMutation({
    mutationFn: (slotId: string) => api.delete(`/api/Schedules/${id}/slots/${slotId}`),
    onSuccess: invalidate,
  })
}

export interface ConstraintInput {
  kind: ScheduleConstraintKind
  queueId?: string | null
  gridSectorId?: string | null
  durationLimit?: DurationString | null
  loadLimitMw?: number | null
}

export function useAddConstraint(id: string) {
  const invalidate = useInvalidate()
  return useMutation({
    mutationFn: (input: ConstraintInput) => api.post<ScheduleConstraint>(`/api/Schedules/${id}/constraints`, input),
    onSuccess: invalidate,
  })
}

export function useRemoveConstraint(id: string) {
  const invalidate = useInvalidate()
  return useMutation({
    mutationFn: (constraintId: string) => api.delete(`/api/Schedules/${id}/constraints/${constraintId}`),
    onSuccess: invalidate,
  })
}
