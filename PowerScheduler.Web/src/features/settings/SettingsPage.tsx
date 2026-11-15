import { Button, Card, Group, NumberInput, PasswordInput, Select, Stack, Switch, Text, TextInput } from '@mantine/core'
import { TimeInput } from '@mantine/dates'
import { useForm } from '@mantine/form'
import { modals } from '@mantine/modals'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { api } from '@/shared/api/http'
import type { Settings } from '@/shared/api/types'
import { isAdmin, useSession } from '@/shared/auth/session'
import { applyFieldErrors, notifyError, notifySaved } from '@/shared/ui/mutations'
import { PageHeader } from '@/shared/ui/PageHeader'
import { QueryState } from '@/shared/ui/QueryState'

const SETTINGS_KEY = ['settings']

const SLOT_LENGTHS = ['15', '30', '60']

export function SettingsPage() {
  const { t } = useTranslation()
  const settings = useQuery({ queryKey: SETTINGS_KEY, queryFn: () => api.get<Settings>('/api/Settings') })

  return (
    <Stack gap="md">
      <PageHeader title={t('nav.settings')} />
      <QueryState query={settings}>{(data) => <SettingsForm key={JSON.stringify(data)} settings={data} />}</QueryState>
    </Stack>
  )
}

/** The wire time is `HH:mm:ss`; the picker works with `HH:mm`. */
const toPickerTime = (value: string) => value.slice(0, 5)

interface UpdateBody {
  dailyGenerationTime: string
  horizonDays: number
  slotLengthMinutes: number
  autoGenerationEnabled: boolean
  allowCriticalCuts: boolean
  aiBaseUrl: string | null
  aiApiKey?: string
}

function SettingsForm({ settings }: { settings: Settings }) {
  const { t } = useTranslation()
  const client = useQueryClient()
  const canEdit = isAdmin(useSession((s) => s.role))
  const form = useForm({
    initialValues: {
      dailyGenerationTime: toPickerTime(settings.dailyGenerationTime),
      horizonDays: settings.horizonDays as number | string,
      slotLengthMinutes: String(settings.slotLengthMinutes),
      autoGenerationEnabled: settings.autoGenerationEnabled,
      allowCriticalCuts: settings.allowCriticalCuts,
      aiBaseUrl: settings.aiBaseUrl ?? '',
      aiApiKey: '',
    },
    validate: {
      dailyGenerationTime: (v) => (/^\d{2}:\d{2}$/.test(v) ? null : t('common.required')),
      horizonDays: (v) => (Number(v) >= 1 && Number(v) <= 7 ? null : t('settings.horizonRange')),
    },
  })

  // Changing a generation setting rebuilds the schedules, so everything built from them is refreshed too.
  const refresh = () =>
    Promise.all(
      ['settings', 'schedules', 'calculations', 'overview'].map((key) => client.invalidateQueries({ queryKey: [key] })),
    )

  const save = useMutation({
    mutationFn: (body: UpdateBody) => api.put<Settings>('/api/Settings', body),
    onSuccess: async () => {
      notifySaved()
      await refresh()
    },
  })
  const reset = useMutation({
    mutationFn: () => api.post<Settings>('/api/Settings/reset-generation'),
    onSuccess: async () => {
      notifySaved()
      await refresh()
    },
    onError: notifyError,
  })

  const submit = (clearKey: boolean) =>
    form.onSubmit(async (values) => {
      try {
        await save.mutateAsync({
          dailyGenerationTime: `${values.dailyGenerationTime}:00`,
          horizonDays: Number(values.horizonDays),
          slotLengthMinutes: Number(values.slotLengthMinutes),
          autoGenerationEnabled: values.autoGenerationEnabled,
          allowCriticalCuts: values.allowCriticalCuts,
          aiBaseUrl: values.aiBaseUrl.trim() || null,
          // null keeps the stored key, an empty string removes it
          aiApiKey: clearKey ? '' : values.aiApiKey || undefined,
        })
      } catch (error) {
        if (!applyFieldErrors(form, error)) notifyError(error)
      }
    })

  const confirmReset = () =>
    modals.openConfirmModal({
      title: t('settings.resetConfirm'),
      labels: { confirm: t('settings.reset'), cancel: t('common.cancel') },
      onConfirm: () => reset.mutate(),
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
          <Stack gap="md">
            <Text className="ps-heading">{t('settings.generation')}</Text>
            <TimeInput
              label={t('settings.dailyTime')}
              description={t('settings.dailyTimeHint')}
              readOnly={!canEdit}
              {...form.getInputProps('dailyGenerationTime')}
            />
            <NumberInput
              label={t('settings.horizon')}
              description={t('settings.horizonHint')}
              min={1}
              max={7}
              allowDecimal={false}
              clampBehavior="strict"
              readOnly={!canEdit}
              {...form.getInputProps('horizonDays')}
            />
            <Select
              label={t('settings.slotLength')}
              description={t('settings.slotLengthHint')}
              data={SLOT_LENGTHS.map((value) => ({ value, label: t('settings.minutes', { count: Number(value) }) }))}
              allowDeselect={false}
              readOnly={!canEdit}
              {...form.getInputProps('slotLengthMinutes')}
            />
            <Switch
              label={t('settings.autoGeneration')}
              description={t('settings.autoGenerationHint')}
              disabled={!canEdit}
              {...form.getInputProps('autoGenerationEnabled', { type: 'checkbox' })}
            />
            <Switch
              label={t('settings.criticalCuts')}
              description={t('settings.criticalCutsHint')}
              disabled={!canEdit}
              {...form.getInputProps('allowCriticalCuts', { type: 'checkbox' })}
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
            <Button variant="default" onClick={confirmReset} loading={reset.isPending}>
              {t('settings.reset')}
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
