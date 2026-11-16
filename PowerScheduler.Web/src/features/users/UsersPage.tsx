import { ActionIcon, Button, Group, Modal, PasswordInput, Stack, TextInput } from '@mantine/core'
import { useForm } from '@mantine/form'
import { IconTrash } from '@tabler/icons-react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { api } from '@/shared/api/http'
import type { PagedResult, User } from '@/shared/api/types'
import { useSession } from '@/shared/auth/session'
import { DataTable } from '@/shared/ui/DataTable'
import { PAGE_SIZE, usePageParam } from '@/shared/ui/paging'
import { applyFieldErrors, confirmDelete, notifyError, notifySaved } from '@/shared/ui/mutations'
import { PageHeader } from '@/shared/ui/PageHeader'
import { StatusText } from '@/shared/ui/StatusText'
import { formatDateTime } from '@/shared/time'

function useUsers(page: number) {
  return useQuery({
    queryKey: ['users', page],
    queryFn: () => api.get<PagedResult<User>>('/api/Users', { page, pageSize: PAGE_SIZE }),
  })
}

export function UsersPage() {
  const { t, i18n } = useTranslation()
  const client = useQueryClient()
  const me = useSession((s) => s.username)
  const [page, setPage] = usePageParam()
  const users = useUsers(page)
  const [creating, setCreating] = useState(false)
  const remove = useMutation({
    mutationFn: (id: string) => api.delete(`/api/Users/${id}`),
    onSuccess: () => client.invalidateQueries({ queryKey: ['users'] }),
  })

  return (
    <>
      <PageHeader title={t('nav.users')} actions={<Button onClick={() => setCreating(true)}>{t('users.create')}</Button>} />
      <DataTable
        query={users}
        page={page}
        onPageChange={setPage}
        rowKey={(u) => u.id}
        columns={[
          { header: t('users.username'), cell: (u) => u.username },
          { header: t('users.role'), cell: (u) => t(`topbar.role.${u.role}`) },
          {
            header: t('common.status'),
            cell: (u) => (
              <StatusText color={u.isActive ? 'green' : 'gray'}>
                {u.isActive ? t('common.enabled') : t('common.disabled')}
              </StatusText>
            ),
          },
          { header: t('users.created'), hideOnMobile: true, cell: (u) => formatDateTime(u.createdAt, i18n.language) },
          {
            header: t('common.actions'),
            width: 80,
            cell: (u) => (
              <ActionIcon
                variant="subtle"
                color="red"
                disabled={u.username === me}
                aria-label={t('common.delete')}
                onClick={() => confirmDelete(() => remove.mutateAsync(u.id))}
              >
                <IconTrash size={16} />
              </ActionIcon>
            ),
          },
        ]}
      />
      {creating && <CreateModerator onClose={() => setCreating(false)} />}
    </>
  )
}

function CreateModerator({ onClose }: { onClose: () => void }) {
  const { t } = useTranslation()
  const client = useQueryClient()
  const create = useMutation({
    mutationFn: (input: { username: string; password: string }) => api.post<User>('/api/Users', input),
    onSuccess: () => client.invalidateQueries({ queryKey: ['users'] }),
  })
  const form = useForm({
    initialValues: { username: '', password: '' },
    validate: {
      username: (v) => (v.trim() ? null : t('common.required')),
      password: (v) => (v ? null : t('common.required')),
    },
  })

  const submit = form.onSubmit(async (values) => {
    try {
      await create.mutateAsync({ username: values.username.trim(), password: values.password })
      notifySaved()
      onClose()
    } catch (error) {
      if (!applyFieldErrors(form, error)) notifyError(error)
    }
  })

  return (
    <Modal opened onClose={onClose} title={t('users.create')}>
      <form onSubmit={(e) => void submit(e)}>
        <Stack>
          <TextInput label={t('users.username')} required {...form.getInputProps('username')} />
          <PasswordInput label={t('auth.password')} required {...form.getInputProps('password')} />
          <Group justify="flex-end">
            <Button variant="default" onClick={onClose}>
              {t('common.cancel')}
            </Button>
            <Button type="submit" loading={create.isPending}>
              {t('common.save')}
            </Button>
          </Group>
        </Stack>
      </form>
    </Modal>
  )
}
