import { Button, Card, Group, NumberInput, PasswordInput, Select, Stack, Switch, Text, TextInput } from '@mantine/core'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { usePluginSettings, useSavePluginSettings } from '@/features/widgets/api'
import type { PluginSettingField, PluginSettingsSection } from '@/shared/api/types'
import { isAdmin, useSession } from '@/shared/auth/session'
import { localName } from '@/shared/i18n/localName'
import { notifyError, notifySaved } from '@/shared/ui/mutations'

/**
 * One card per switched-on plugin that declares settings. Staff can read them, only an administrator can change
 * them. The plugin only describes the fields; this draws them and the server checks the values.
 */
export function PluginSettingsCards() {
  const sections = usePluginSettings()

  return (
    <>
      {(sections.data ?? []).map((section) => (
        // The values come from the server, so a saved change redraws the form with what is stored.
        <PluginSettingsCard key={`${section.pluginId}-${JSON.stringify(section.fields.map((field) => field.value))}`} section={section} />
      ))}
    </>
  )
}

type FormValues = Record<string, string | boolean>

function initialValue(field: PluginSettingField): string | boolean {
  if (field.type === 'toggle') return (field.value ?? field.default ?? 'false') === 'true'
  if (field.type === 'secret') return ''
  return field.value ?? field.default ?? ''
}

function PluginSettingsCard({ section }: { section: PluginSettingsSection }) {
  const { t, i18n } = useTranslation()
  const canEdit = isAdmin(useSession((state) => state.role))
  const save = useSavePluginSettings(section.pluginId)
  const [values, setValues] = useState<FormValues>(() =>
    Object.fromEntries(section.fields.map((field) => [field.key, initialValue(field)])),
  )
  const set = (key: string, value: string | boolean) => setValues((current) => ({ ...current, [key]: value }))

  const submit = async () => {
    const body: Record<string, string | null> = {}
    for (const field of section.fields) {
      const value = values[field.key]
      if (field.type === 'secret') {
        // a secret left empty stays as it is
        body[field.key] = typeof value === 'string' && value.length > 0 ? value : null
      } else if (field.type === 'toggle') {
        body[field.key] = String(value === true)
      } else {
        body[field.key] = typeof value === 'string' ? value : ''
      }
    }
    try {
      await save.mutateAsync(body)
      notifySaved()
    } catch (error) {
      notifyError(error)
    }
  }

  const removeSecret = async (key: string) => {
    try {
      await save.mutateAsync({ [key]: '' })
      notifySaved()
    } catch (error) {
      notifyError(error)
    }
  }

  return (
    <form
      onSubmit={(event) => {
        event.preventDefault()
        void submit()
      }}
    >
      <Card p="lg">
        <Stack gap="md">
          <div>
            <Text className="ps-heading">{localName(section.pluginName, i18n.language)}</Text>
            <Text size="xs" c="dimmed">
              {t('settings.pluginSection')}
            </Text>
          </div>
          {!canEdit && (
            <Text size="sm" c="dimmed">
              {t('settings.pluginReadOnly')}
            </Text>
          )}
          {section.fields.map((field) => (
            <PluginField
              key={field.key}
              field={field}
              value={values[field.key] ?? ''}
              readOnly={!canEdit}
              onChange={(value) => set(field.key, value)}
              onRemoveSecret={() => void removeSecret(field.key)}
              busy={save.isPending}
            />
          ))}
          {canEdit && (
            <Group>
              <Button type="submit" loading={save.isPending}>
                {t('common.save')}
              </Button>
            </Group>
          )}
        </Stack>
      </Card>
    </form>
  )
}

interface FieldProps {
  field: PluginSettingField
  value: string | boolean
  readOnly: boolean
  busy: boolean
  onChange: (value: string | boolean) => void
  onRemoveSecret: () => void
}

function PluginField({ field, value, readOnly, busy, onChange, onRemoveSecret }: FieldProps) {
  const { t, i18n } = useTranslation()
  const label = localName(field.label, i18n.language)
  const description = field.description ? localName(field.description, i18n.language) : undefined

  switch (field.type) {
    case 'toggle':
      return (
        <Switch
          label={label}
          description={description}
          checked={value === true}
          disabled={readOnly}
          onChange={(event) => onChange(event.currentTarget.checked)}
        />
      )

    case 'number':
      return (
        <NumberInput
          label={label}
          description={description}
          required={field.required}
          min={field.min ?? undefined}
          max={field.max ?? undefined}
          readOnly={readOnly}
          value={typeof value === 'string' && value !== '' ? Number(value) : ''}
          onChange={(next) => onChange(next === '' ? '' : String(next))}
        />
      )

    case 'select':
      return (
        <Select
          label={label}
          description={description}
          required={field.required}
          readOnly={readOnly}
          allowDeselect={!field.required}
          data={field.options.map((option) => ({ value: option.value, label: localName(option.label, i18n.language) }))}
          value={typeof value === 'string' && value !== '' ? value : null}
          onChange={(next) => onChange(next ?? '')}
        />
      )

    case 'secret':
      return (
        <Stack gap={4}>
          <PasswordInput
            label={label}
            description={description ?? (field.hasValue ? t('settings.keyConfigured') : t('settings.keyNotConfigured'))}
            placeholder={field.hasValue ? t('settings.keyKeep') : ''}
            required={field.required && !field.hasValue}
            readOnly={readOnly}
            autoComplete="new-password"
            value={typeof value === 'string' ? value : ''}
            onChange={(event) => onChange(event.currentTarget.value)}
          />
          {!readOnly && field.hasValue && (
            <Group>
              <Button variant="default" size="compact-sm" disabled={busy} onClick={onRemoveSecret}>
                {t('settings.removeKey')}
              </Button>
            </Group>
          )}
        </Stack>
      )

    default:
      return (
        <TextInput
          label={label}
          description={description}
          required={field.required}
          readOnly={readOnly}
          value={typeof value === 'string' ? value : ''}
          onChange={(event) => onChange(event.currentTarget.value)}
        />
      )
  }
}
