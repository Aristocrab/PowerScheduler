import { Button, Card, Group, Loader, NumberInput, PasswordInput, Select, Stack, Switch, Text, TextInput } from '@mantine/core'
import { TimeInput } from '@mantine/dates'
import { useForm } from '@mantine/form'
import { useDebouncedValue } from '@mantine/hooks'
import { modals } from '@mantine/modals'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { api } from '@/shared/api/http'
import type { Settings } from '@/shared/api/types'
import { isAdmin, useSession } from '@/shared/auth/session'
import { applyFieldErrors, notifyError, notifySaved } from '@/shared/ui/mutations'
import { PageHeader } from '@/shared/ui/PageHeader'
import { PluginSettingsCards } from './PluginSettingsCards'
import { QueryState } from '@/shared/ui/QueryState'

const SETTINGS_KEY = ['settings']
const SLOT_LENGTHS = ['15', '30', '60']

export function SettingsPage() {
  const { t } = useTranslation()
  const settings = useQuery({ queryKey: SETTINGS_KEY, queryFn: () => api.get<Settings>('/api/Settings') })

  return (
    <Stack gap="md">
      <PageHeader title={t('nav.settings')} />
      <QueryState query={settings}>
        {(data) => (
          <Stack gap="lg" maw={640}>
            <GenerationCard key={`generation-${JSON.stringify(data)}`} settings={data} />
            <AiCard key={`ai-${JSON.stringify(data)}`} settings={data} />
            <PluginSettingsCards />
          </Stack>
        )}
      </QueryState>
    </Stack>
  )
}

/** The wire time is `HH:mm:ss`; the picker works with `HH:mm`. */
const toPickerTime = (value: string) => value.slice(0, 5)

interface GenerationBody {
  dailyGenerationTime: string
  horizonDays: number
  slotLengthMinutes: number
  autoGenerationEnabled: boolean
  allowCriticalCuts: boolean
}

/** Moderators and admins can change how schedules are generated. */
function GenerationCard({ settings }: { settings: Settings }) {
  const { t } = useTranslation()
  const client = useQueryClient()
  const form = useForm({
    initialValues: {
      dailyGenerationTime: toPickerTime(settings.dailyGenerationTime),
      horizonDays: settings.horizonDays as number | string,
      slotLengthMinutes: String(settings.slotLengthMinutes),
      autoGenerationEnabled: settings.autoGenerationEnabled,
      allowCriticalCuts: settings.allowCriticalCuts,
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
    mutationFn: (body: GenerationBody) => api.put<Settings>('/api/Settings/generation', body),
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

  const submit = form.onSubmit(async (values) => {
    try {
      await save.mutateAsync({
        dailyGenerationTime: `${values.dailyGenerationTime}:00`,
        horizonDays: Number(values.horizonDays),
        slotLengthMinutes: Number(values.slotLengthMinutes),
        autoGenerationEnabled: values.autoGenerationEnabled,
        allowCriticalCuts: values.allowCriticalCuts,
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
    <form onSubmit={(e) => void submit(e)}>
      <Card p="lg">
        <Stack gap="md">
          <Text className="ps-heading">{t('settings.generation')}</Text>
          <TimeInput
            label={t('settings.dailyTime')}
            description={t('settings.dailyTimeHint')}
            {...form.getInputProps('dailyGenerationTime')}
          />
          <NumberInput
            label={t('settings.horizon')}
            description={t('settings.horizonHint')}
            min={1}
            max={7}
            allowDecimal={false}
            clampBehavior="strict"
            {...form.getInputProps('horizonDays')}
          />
          <Select
            label={t('settings.slotLength')}
            description={t('settings.slotLengthHint')}
            data={SLOT_LENGTHS.map((value) => ({ value, label: t('settings.minutes', { count: Number(value) }) }))}
            allowDeselect={false}
            {...form.getInputProps('slotLengthMinutes')}
          />
          <Switch
            label={t('settings.autoGeneration')}
            description={t('settings.autoGenerationHint')}
            {...form.getInputProps('autoGenerationEnabled', { type: 'checkbox' })}
          />
          <Switch
            label={t('settings.criticalCuts')}
            description={t('settings.criticalCutsHint')}
            {...form.getInputProps('allowCriticalCuts', { type: 'checkbox' })}
          />
          <Group>
            <Button type="submit" loading={save.isPending}>
              {t('common.save')}
            </Button>
            <Button variant="default" onClick={confirmReset} loading={reset.isPending}>
              {t('settings.reset')}
            </Button>
          </Group>
        </Stack>
      </Card>
    </form>
  )
}

interface AiBody {
  aiBaseUrl: string | null
  aiModel: string | null
  aiApiKey?: string
}

/** Only admins can change the connection to the AI service; moderators see it read-only. */
function AiCard({ settings }: { settings: Settings }) {
  const { t } = useTranslation()
  const client = useQueryClient()
  const canEdit = isAdmin(useSession((s) => s.role))
  const form = useForm({
    initialValues: {
      aiBaseUrl: settings.aiBaseUrl ?? '',
      aiModel: settings.aiModel ?? '',
      aiApiKey: '',
    },
  })

  // The chat button only appears when the AI is configured, so its status is refreshed with the settings.
  const save = useMutation({
    mutationFn: (body: AiBody) => api.put<Settings>('/api/Settings/ai', body),
    onSuccess: async () => {
      notifySaved()
      await Promise.all([
        client.invalidateQueries({ queryKey: ['settings'] }),
        client.invalidateQueries({ queryKey: ['chat', 'status'] }),
      ])
    },
  })

  const submit = (clearKey: boolean) =>
    form.onSubmit(async (values) => {
      try {
        await save.mutateAsync({
          aiBaseUrl: values.aiBaseUrl.trim() || null,
          aiModel: values.aiModel.trim() || null,
          // null keeps the stored key, an empty string removes it
          aiApiKey: clearKey ? '' : values.aiApiKey || undefined,
        })
      } catch (error) {
        if (!applyFieldErrors(form, error)) notifyError(error)
      }
    })

  return (
    <form onSubmit={(e) => void submit(false)(e)}>
      <Card p="lg">
        <Stack gap="sm">
          <Text className="ps-heading">{t('settings.ai')}</Text>
          <Text size="sm" c="dimmed">
            {t('settings.aiHint')}
          </Text>
          {!canEdit && (
            <Text size="sm" c="dimmed">
              {t('settings.readOnly')}
            </Text>
          )}
          <TextInput
            label={t('settings.aiBaseUrl')}
            placeholder="https://api.openai.com/v1"
            readOnly={!canEdit}
            {...form.getInputProps('aiBaseUrl')}
          />
          <ModelField
            baseUrl={form.values.aiBaseUrl}
            apiKey={form.values.aiApiKey}
            keyConfigured={settings.aiApiKeyConfigured}
            readOnly={!canEdit}
            inputProps={form.getInputProps('aiModel')}
          />
          <PasswordInput
            label={t('settings.aiApiKey')}
            description={
              settings.aiApiKeyConfigured ? (
                <Text span size="xs" c="green">
                  {t('settings.keyConfigured')}
                </Text>
              ) : (
                t('settings.keyNotConfigured')
              )
            }
            placeholder={settings.aiApiKeyConfigured ? t('settings.keyKeep') : ''}
            readOnly={!canEdit}
            autoComplete="new-password"
            {...form.getInputProps('aiApiKey')}
          />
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
      </Card>
    </form>
  )
}

type ModelInputProps = ReturnType<ReturnType<typeof useForm<{ aiModel: string }>>['getInputProps']>

/**
 * The model is picked from the list the AI service offers; the list loads by itself as soon as the URL and a
 * key (typed or saved) are known. A service without a list gets a plain text field instead.
 */
function ModelField({
  baseUrl,
  apiKey,
  keyConfigured,
  readOnly,
  inputProps,
}: {
  baseUrl: string
  apiKey: string
  keyConfigured: boolean
  readOnly: boolean
  inputProps: ModelInputProps
}) {
  const { t } = useTranslation()
  const [debounced] = useDebouncedValue({ baseUrl: baseUrl.trim(), apiKey }, 600)
  const canLoad = !readOnly && debounced.baseUrl !== '' && (debounced.apiKey !== '' || keyConfigured)
  const models = useQuery({
    queryKey: ['ai-models', debounced.baseUrl, debounced.apiKey],
    queryFn: () =>
      api.post<{ models: string[] }>('/api/Settings/ai/models', {
        aiBaseUrl: debounced.baseUrl || null,
        aiApiKey: debounced.apiKey || null,
      }),
    enabled: canLoad,
    retry: false,
    staleTime: 5 * 60_000,
  })

  const current = typeof inputProps.value === 'string' ? inputProps.value : ''
  if (!models.data) {
    return (
      <TextInput
        label={t('settings.aiModel')}
        description={models.isError ? t('settings.modelsFailed') : t('settings.aiModelHint')}
        readOnly={readOnly}
        rightSection={models.isFetching ? <Loader size="xs" /> : undefined}
        {...inputProps}
      />
    )
  }

  // the saved model stays selectable even when the service no longer lists it
  const data = current && !models.data.models.includes(current) ? [current, ...models.data.models] : models.data.models
  return (
    <Select
      label={t('settings.aiModel')}
      description={t('settings.aiModelHint')}
      data={data}
      searchable
      clearable
      nothingFoundMessage={t('common.empty')}
      readOnly={readOnly}
      {...inputProps}
      value={current || null}
      onChange={(value) => inputProps.onChange(value ?? '')}
    />
  )
}
