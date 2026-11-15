import { MantineProvider } from '@mantine/core'
import { ModalsProvider } from '@mantine/modals'
import { Notifications } from '@mantine/notifications'
import { QueryClientProvider } from '@tanstack/react-query'
import { useEffect } from 'react'
import { RouterProvider } from 'react-router'
import { restoreSession } from '@/shared/api/http'
import { queryClient } from '@/shared/api/queryClient'
import { useChatStore } from '@/features/chat/chatStore'
import { router } from './router'
import { theme } from './theme'

export function App() {
  const chatOpen = useChatStore((state) => state.open)

  useEffect(() => {
    void restoreSession()
  }, [])

  return (
    <>
      <MantineProvider theme={theme} forceColorScheme="dark">
        <ModalsProvider>
          <QueryClientProvider client={queryClient}>
            <Notifications
              position="bottom-right"
              styles={{ root: { bottom: chatOpen ? 'calc(min(560px, calc(100vh - 104px)) + 104px)' : undefined } }}
            />
            <RouterProvider router={router} />
          </QueryClientProvider>
        </ModalsProvider>
      </MantineProvider>
    </>
  )
}
