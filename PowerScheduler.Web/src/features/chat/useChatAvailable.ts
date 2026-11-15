import { useQuery } from '@tanstack/react-query'
import { api } from '@/shared/api/http'

/** Whether the AI is configured; the chat (and everything that points to it) exists only then. */
export function useChatAvailable(): boolean {
  const status = useQuery({
    queryKey: ['chat', 'status'],
    queryFn: () => api.get<{ available: boolean }>('/api/Chat/status'),
    staleTime: 60_000,
  })
  return status.data?.available === true
}
