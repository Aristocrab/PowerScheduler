import { createBrowserRouter } from 'react-router'
import { LoginPage } from '@/features/auth/LoginPage'
import { DashboardPage } from '@/features/dashboard/components/DashboardPage'
import { NotFoundPage, RouteErrorPage } from './ErrorPages'
import { RequireAccess } from './RequireAccess'
import { Shell } from './Shell'

// The landing page and the login stay in the first download; every other page is fetched when it is opened.
export const router = createBrowserRouter([
  {
    element: <Shell />,
    errorElement: <RouteErrorPage />,
    children: [
      { index: true, element: <DashboardPage /> },
      { path: 'login', element: <LoginPage /> },
      {
        element: <RequireAccess access="moderator" />,
        children: [
          {
            path: 'schedules',
            lazy: async () => ({
              Component: (await import('@/features/schedules/components/SchedulesPage')).SchedulesPage,
            }),
          },
          {
            path: 'schedules/:regionId',
            lazy: async () => ({
              Component: (await import('@/features/schedules/components/RegionSchedulePage')).RegionSchedulePage,
            }),
          },
          {
            path: 'calculations',
            lazy: async () => ({
              Component: (await import('@/features/calculations/CalculationsPage')).CalculationsPage,
            }),
          },
          {
            path: 'factors',
            lazy: async () => ({ Component: (await import('@/features/factors/FactorsPage')).FactorsPage }),
          },
          {
            path: 'algorithms',
            lazy: async () => ({ Component: (await import('@/features/algorithms/AlgorithmsPage')).AlgorithmsPage }),
          },
          {
            path: 'capacity',
            lazy: async () => ({ Component: (await import('@/features/capacity/CapacityPage')).CapacityPage }),
          },
          {
            path: 'settings',
            lazy: async () => ({ Component: (await import('@/features/settings/SettingsPage')).SettingsPage }),
          },
        ],
      },
      {
        element: <RequireAccess access="admin" />,
        children: [
          {
            path: 'regions',
            lazy: async () => ({
              Component: (await import('@/features/regions/components/RegionsPage')).RegionsPage,
            }),
          },
          {
            path: 'regions/:id',
            lazy: async () => ({
              Component: (await import('@/features/regions/components/RegionDetailPage')).RegionDetailPage,
            }),
          },
          {
            path: 'plugins',
            lazy: async () => ({ Component: (await import('@/features/plugins/PluginsPage')).PluginsPage }),
          },
          {
            path: 'users',
            lazy: async () => ({ Component: (await import('@/features/users/UsersPage')).UsersPage }),
          },
        ],
      },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
])
