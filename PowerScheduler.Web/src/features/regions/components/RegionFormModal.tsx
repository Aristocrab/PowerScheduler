import { Button, Group, Modal, Stack, TextInput } from '@mantine/core'
import { useForm } from '@mantine/form'
import { useTranslation } from 'react-i18next'
import type { Region } from '@/shared/api/types'
import { applyFieldErrors, notifyError, notifySaved } from '@/shared/ui/mutations'
import { useSaveRegion } from '../api'

interface Props {
  onClose: () => void
  region?: Region
}

export function RegionFormModal({ onClose, region }: Props) {
  const { t } = useTranslation()
  const save = useSaveRegion(region?.id)
  const form = useForm({
    initialValues: { name: region?.name ?? '', code: region?.code ?? '' },
    validate: {
      name: (v) => (v.trim() ? null : t('common.required')),
      code: (v) => (v.trim() ? null : t('common.required')),
    },
  })

  const submit = form.onSubmit(async (values) => {
    try {
      await save.mutateAsync({ name: values.name.trim(), code: values.code.trim() })
      notifySaved()
      onClose()
    } catch (error) {
      if (!applyFieldErrors(form, error)) notifyError(error)
    }
  })

  return (
    <Modal opened onClose={onClose} title={region ? t('regions.edit') : t('regions.create')}>
      <form onSubmit={(e) => void submit(e)}>
        <Stack>
          <TextInput label={t('common.name')} required {...form.getInputProps('name')} />
          <TextInput label={t('regions.code')} description={t('regions.codeHint')} required {...form.getInputProps('code')} />
          <Group justify="flex-end">
            <Button variant="default" onClick={onClose}>
              {t('common.cancel')}
            </Button>
            <Button type="submit" loading={save.isPending}>
              {t('common.save')}
            </Button>
          </Group>
        </Stack>
      </form>
    </Modal>
  )
}
