import { Center, Loader } from '@mantine/core'
import { Navigate, Outlet, useLocation } from 'react-router'
import { useSession } from '@/shared/auth/session'
import { ForbiddenPage } from './ErrorPages'
import { type Access, canAccess } from './nav'

/** Route guard: anonymous users go to /login (and come back), wrong role sees a 403 page. */
export function RequireAccess({ access }: { access: Access }) {
  const { role, ready } = useSession()
  const location = useLocation()

  if (!ready) {
    return (
      <Center py="xl">
        <Loader size="sm" />
      </Center>
    )
  }
  if (role === null) return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />
  if (!canAccess(access, role)) return <ForbiddenPage />
  return <Outlet />
}
