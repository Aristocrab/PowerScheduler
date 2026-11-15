import type { UseFormReturnType } from '@mantine/form'
import { modals } from '@mantine/modals'
import { notifications } from '@mantine/notifications'
import { i18n } from '@/shared/i18n'
import { ApiError } from '@/shared/api/http'

/** Puts server-side validation messages (FluentValidation) onto the matching form fields. */
export function applyFieldErrors<T extends Record<string, unknown>>(form: UseFormReturnType<T>, error: unknown): boolean {
  if (!(error instanceof ApiError)) return false
  const entries = Object.entries(error.fieldErrors)
  if (entries.length === 0) return false
  for (const [field, messages] of entries) {
    if (field in form.values) form.setFieldError(field, messages.join(' '))
  }
  return true
}

export function notifyError(error: unknown) {
  const message = error instanceof ApiError ? error.message : i18n.t('common.error')
  notifications.show({ color: 'red', message })
}

export function notifySaved() {
  notifications.show({ color: 'green', message: i18n.t('common.saved') })
}

export function notifyDeleted() {
  notifications.show({ color: 'green', message: i18n.t('common.deleted') })
}

export function notifyPluginState(name: string, enabled: boolean) {
  notifications.show({
    color: 'green',
    message: i18n.t(enabled ? 'plugins.enabledNotification' : 'plugins.disabledNotification', { name }),
  })
}

/** Opens a confirm dialog and runs `action` on confirmation; 409 shows the has-dependents message. */
export function confirmDelete(action: () => Promise<unknown>) {
  modals.openConfirmModal({
    title: i18n.t('common.confirmDelete'),
    labels: { confirm: i18n.t('common.delete'), cancel: i18n.t('common.cancel') },
    confirmProps: { color: 'red' },
    onConfirm: () => {
      action()
        .then(() => notifications.show({ color: 'green', message: i18n.t('common.deleted') }))
        .catch((error: unknown) => {
          if (error instanceof ApiError && error.status === 409) {
            notifications.show({ color: 'red', message: i18n.t('common.deleteBlocked') })
          } else {
            notifyError(error)
          }
        })
    },
  })
}
