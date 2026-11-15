import { Alert, Center, Loader } from '@mantine/core'
import { useTranslation } from 'react-i18next'
import { Navigate, Outlet, useLocation } from 'react-router'
import { useSession } from '@/shared/auth/session'
import { type Access, canAccess } from './nav'

/** Route guard: anonymous users go to /login (and come back), wrong role sees a 403 message. */
export function RequireAccess({ access }: { access: Access }) {
  const { t } = useTranslation()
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
  if (!canAccess(access, role)) return <Alert color="red">{t('auth.forbidden')}</Alert>
  return <Outlet />
}
