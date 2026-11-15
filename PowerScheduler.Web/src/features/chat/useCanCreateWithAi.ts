import { isAdmin, useSession } from '@/shared/auth/session'
import { useChatAvailable } from './useChatAvailable'

export function useCanCreateWithAi() {
  const available = useChatAvailable()
  const admin = isAdmin(useSession((s) => s.role))
  return available && admin
}
