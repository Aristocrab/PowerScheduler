import { Alert, Button, Card, Center, PasswordInput, Stack, TextInput, Title } from '@mantine/core'
import { useForm } from '@mantine/form'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Navigate, useLocation, useNavigate } from 'react-router'
import { ApiError, login } from '@/shared/api/http'
import { useSession } from '@/shared/auth/session'

export function LoginPage() {
  const { t } = useTranslation()
  const role = useSession((s) => s.role)
  const navigate = useNavigate()
  const location = useLocation()
  const from = (location.state as { from?: string } | null)?.from ?? '/'
  const [failed, setFailed] = useState(false)
  const [busy, setBusy] = useState(false)
  const form = useForm({ initialValues: { username: '', password: '' } })

  if (role) return <Navigate to={from} replace />

  const submit = async (values: { username: string; password: string }) => {
    setBusy(true)
    setFailed(false)
    try {
      await login(values.username, values.password)
      void navigate(from, { replace: true })
    } catch (error) {
      if (error instanceof ApiError) setFailed(true)
      else throw error
    } finally {
      setBusy(false)
    }
  }

  return (
    <Center h="70vh">
      <Card withBorder w="100%" maw={360} p="lg">
        <form onSubmit={form.onSubmit((values) => void submit(values))}>
          <Stack>
            <Title order={3}>{t('auth.title')}</Title>
            {failed && <Alert color="red">{t('auth.invalid')}</Alert>}
            <TextInput label={t('auth.username')} autoComplete="username" autoFocus required {...form.getInputProps('username')} />
            <PasswordInput label={t('auth.password')} autoComplete="current-password" required {...form.getInputProps('password')} />
            <Button type="submit" loading={busy}>
              {t('auth.submit')}
            </Button>
          </Stack>
        </form>
      </Card>
    </Center>
  )
}
