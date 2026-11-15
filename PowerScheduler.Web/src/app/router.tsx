import { lazy, Suspense } from 'react'
import { createBrowserRouter } from 'react-router'
import { DashboardPage } from '@/features/dashboard/components/DashboardPage'
import { LoginPage } from '@/features/auth/LoginPage'
import { RequireAccess } from './RequireAccess'
import { Shell } from './Shell'
import { StubPage } from './StubPage'

const lazyStub = (titleKey: string) => {
  const Page = lazy(() => Promise.resolve({ default: () => <StubPage titleKey={titleKey} /> }))
  return (
    <Suspense fallback={null}>
      <Page />
    </Suspense>
  )
}

export const router = createBrowserRouter([
  {
    element: <Shell />,
    children: [
      { index: true, element: <DashboardPage /> },
      { path: 'login', element: <LoginPage /> },
      {
        element: <RequireAccess access="moderator" />,
        children: [
          { path: 'schedules', element: lazyStub('nav.schedules') },
          { path: 'calculations', element: lazyStub('nav.calculations') },
          { path: 'factors', element: lazyStub('nav.factors') },
          { path: 'holidays', element: lazyStub('nav.holidays') },
        ],
      },
      {
        element: <RequireAccess access="admin" />,
        children: [
          { path: 'regions', element: lazyStub('nav.regions') },
          { path: 'plugins', element: lazyStub('nav.plugins') },
          { path: 'users', element: lazyStub('nav.users') },
        ],
      },
    ],
  },
])
