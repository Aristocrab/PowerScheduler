import { MantineProvider } from '@mantine/core'
import { ModalsProvider } from '@mantine/modals'
import { Notifications } from '@mantine/notifications'
import { QueryClientProvider } from '@tanstack/react-query'
import { useEffect } from 'react'
import { RouterProvider } from 'react-router'
import { restoreSession } from '@/shared/api/http'
import { queryClient } from '@/shared/api/queryClient'
import { router } from './router'
import { theme } from './theme'

export function App() {
  useEffect(() => {
    void restoreSession()
  }, [])

  return (
    <>
      <MantineProvider theme={theme} forceColorScheme="dark">
        <ModalsProvider>
          <QueryClientProvider client={queryClient}>
            <Notifications position="bottom-right" style={{ bottom: 88 }} />
            <RouterProvider router={router} />
          </QueryClientProvider>
        </ModalsProvider>
      </MantineProvider>
    </>
  )
}
