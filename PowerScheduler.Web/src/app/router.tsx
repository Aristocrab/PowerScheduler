import { createBrowserRouter } from 'react-router'
import { LoginPage } from '@/features/auth/LoginPage'
import { CalculationsPage } from '@/features/calculations/CalculationsPage'
import { DashboardPage } from '@/features/dashboard/components/DashboardPage'
import { FactorsPage } from '@/features/factors/FactorsPage'
import { HolidaysPage } from '@/features/holidays/HolidaysPage'
import { PluginsPage } from '@/features/plugins/PluginsPage'
import { RegionDetailPage } from '@/features/regions/components/RegionDetailPage'
import { RegionsPage } from '@/features/regions/components/RegionsPage'
import { ScheduleDetailPage } from '@/features/schedules/components/ScheduleDetailPage'
import { SchedulesPage } from '@/features/schedules/components/SchedulesPage'
import { UsersPage } from '@/features/users/UsersPage'
import { NotFoundPage, RouteErrorPage } from './ErrorPages'
import { RequireAccess } from './RequireAccess'
import { Shell } from './Shell'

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
          { path: 'schedules', element: <SchedulesPage /> },
          { path: 'schedules/:id', element: <ScheduleDetailPage /> },
          { path: 'calculations', element: <CalculationsPage /> },
          { path: 'factors', element: <FactorsPage /> },
          { path: 'holidays', element: <HolidaysPage /> },
        ],
      },
      {
        element: <RequireAccess access="admin" />,
        children: [
          { path: 'regions', element: <RegionsPage /> },
          { path: 'regions/:id', element: <RegionDetailPage /> },
          { path: 'plugins', element: <PluginsPage /> },
          { path: 'users', element: <UsersPage /> },
        ],
      },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
])
