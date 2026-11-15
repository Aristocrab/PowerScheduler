import { Button, Card, Group, PasswordInput, Stack, Text, TextInput } from '@mantine/core'
import { TimeInput } from '@mantine/dates'
import { useForm } from '@mantine/form'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { api } from '@/shared/api/http'
import type { Settings } from '@/shared/api/types'
import { isAdmin, useSession } from '@/shared/auth/session'
import { applyFieldErrors, notifyError, notifySaved } from '@/shared/ui/mutations'
import { PageHeader } from '@/shared/ui/PageHeader'
import { QueryState } from '@/shared/ui/QueryState'

export function SettingsPage() {
  const { t } = useTranslation()
  const settings = useQuery({ queryKey: ['settings'], queryFn: () => api.get<Settings>('/api/Settings') })

  return (
    <Stack gap="md">
      <PageHeader title={t('nav.settings')} />
      <QueryState query={settings}>{(data) => <SettingsForm key={JSON.stringify(data)} settings={data} />}</QueryState>
    </Stack>
  )
}

/** The wire time is `HH:mm:ss`; the picker works with `HH:mm`. */
const toPickerTime = (value: string) => value.slice(0, 5)

function SettingsForm({ settings }: { settings: Settings }) {
  const { t } = useTranslation()
  const client = useQueryClient()
  const canEdit = isAdmin(useSession((s) => s.role))
  const form = useForm({
    initialValues: {
      dailyGenerationTime: toPickerTime(settings.dailyGenerationTime),
      aiBaseUrl: settings.aiBaseUrl ?? '',
      aiApiKey: '',
    },
    validate: {
      dailyGenerationTime: (v) => (/^\d{2}:\d{2}$/.test(v) ? null : t('common.required')),
    },
  })

  const save = useMutation({
    mutationFn: (body: { dailyGenerationTime: string; aiBaseUrl: string | null; aiApiKey?: string }) =>
      api.put<Settings>('/api/Settings', body),
    onSuccess: async () => {
      notifySaved()
      await client.invalidateQueries({ queryKey: ['settings'] })
    },
  })

  const submit = (clearKey: boolean) =>
    form.onSubmit(async (values) => {
      try {
        await save.mutateAsync({
          dailyGenerationTime: `${values.dailyGenerationTime}:00`,
          aiBaseUrl: values.aiBaseUrl.trim() || null,
          // null keeps the stored key, an empty string removes it
          aiApiKey: clearKey ? '' : values.aiApiKey || undefined,
        })
      } catch (error) {
        if (!applyFieldErrors(form, error)) notifyError(error)
      }
    })

  return (
    <form onSubmit={(e) => void submit(false)(e)}>
      <Stack gap="lg" maw={640}>
        {!canEdit && (
          <Text size="sm" c="dimmed">
            {t('settings.readOnly')}
          </Text>
        )}

        <Card p="lg">
          <Stack gap="sm">
            <Text className="ps-heading">{t('settings.generation')}</Text>
            <TimeInput
              label={t('settings.dailyTime')}
              description={t('settings.dailyTimeHint')}
              readOnly={!canEdit}
              w={180}
              {...form.getInputProps('dailyGenerationTime')}
            />
          </Stack>
        </Card>

        <Card p="lg">
          <Stack gap="sm">
            <Text className="ps-heading">{t('settings.ai')}</Text>
            <Text size="sm" c="dimmed">
              {t('settings.aiHint')}
            </Text>
            <TextInput
              label={t('settings.aiBaseUrl')}
              placeholder="https://api.openai.com/v1"
              readOnly={!canEdit}
              {...form.getInputProps('aiBaseUrl')}
            />
            <PasswordInput
              label={t('settings.aiApiKey')}
              description={settings.aiApiKeyConfigured ? t('settings.keyConfigured') : t('settings.keyNotConfigured')}
              placeholder={settings.aiApiKeyConfigured ? t('settings.keyKeep') : ''}
              readOnly={!canEdit}
              autoComplete="new-password"
              {...form.getInputProps('aiApiKey')}
            />
          </Stack>
        </Card>

        {canEdit && (
          <Group>
            <Button type="submit" loading={save.isPending}>
              {t('common.save')}
            </Button>
            {settings.aiApiKeyConfigured && (
              <Button variant="default" onClick={() => void submit(true)()} disabled={save.isPending}>
                {t('settings.removeKey')}
              </Button>
            )}
          </Group>
        )}
      </Stack>
    </form>
  )
}
