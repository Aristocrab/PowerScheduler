import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/shared/api/http'
import { POLL_INTERVAL_MS } from '@/shared/api/queryClient'
import type { PluginSettingsSection, WidgetData, WidgetDescriptor } from '@/shared/api/types'

/** The dashboard widgets of the switched-on plugins. */
export function useWidgetList() {
  return useQuery({
    queryKey: ['widgets'],
    queryFn: () => api.get<WidgetDescriptor[]>('/api/Widgets'),
    refetchInterval: POLL_INTERVAL_MS * 4,
  })
}

/** What one widget shows. The server caches it for a minute, so polling faster would only repeat the answer. */
export function useWidgetData(key: string, language: string, enabled: boolean) {
  return useQuery({
    queryKey: ['widgets', key, language],
    queryFn: () => api.get<WidgetData>(`/api/Widgets/${encodeURIComponent(key)}/data`, { language }),
    refetchInterval: POLL_INTERVAL_MS * 4,
    enabled,
  })
}

export const PLUGIN_SETTINGS_KEY = ['plugin-settings']

export function usePluginSettings() {
  return useQuery({
    queryKey: PLUGIN_SETTINGS_KEY,
    queryFn: () => api.get<PluginSettingsSection[]>('/api/PluginSettings'),
  })
}

/** Empty text clears a setting; for a secret, `null` leaves it as it is. */
export function useSavePluginSettings(pluginId: string) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (values: Record<string, string | null>) =>
      api.put<PluginSettingsSection>(`/api/PluginSettings/${pluginId}`, { values }),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: PLUGIN_SETTINGS_KEY })
      await client.invalidateQueries({ queryKey: ['widgets'] })
    },
  })
}
