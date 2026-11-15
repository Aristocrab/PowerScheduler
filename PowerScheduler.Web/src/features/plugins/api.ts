import { useQuery } from '@tanstack/react-query'
import { api } from '@/shared/api/http'
import type { Plugin } from '@/shared/api/types'

export function usePlugin(id: string) {
  return useQuery({ queryKey: ['plugins', 'one', id], queryFn: () => api.get<Plugin>(`/api/Plugins/${id}`) })
}
