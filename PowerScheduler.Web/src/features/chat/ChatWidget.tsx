import { ActionIcon, Button, Code, Group, Loader, Modal, Paper, Stack, Text, Textarea } from '@mantine/core'
import { IconMessageChatbot, IconSend, IconX } from '@tabler/icons-react'
import { notifications } from '@mantine/notifications'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { Plugin } from '@/shared/api/types'
import { api } from '@/shared/api/http'
import { localName } from '@/shared/i18n/localName'
import { useSession } from '@/shared/auth/session'
import { useCanCreateWithAi } from './useCanCreateWithAi'
import { notifyPluginState, notifySaved } from '@/shared/ui/mutations'
import { useChatStore } from './chatStore'
import { SimpleMarkdown } from './SimpleMarkdown'
import { useChatAvailable } from './useChatAvailable'
import { streamChat, type ChatStreamEvent, type ToolRequest, type WireMessage } from './stream'

interface UserItem {
  id: number
  kind: 'user'
  text: string
}

/** The user's answer to the confirmations of the message before it; the server needs it, the screen does not. */
interface DecisionItem {
  id: number
  kind: 'decision'
  approved: boolean
  toolRequests: ToolRequest[]
}

interface AssistantItem {
  id: number
  kind: 'assistant'
  text: string
  followUps: string[]
  status: 'streaming' | 'done' | 'error'
  errorCode?: string
  toolRequests: ToolRequest[]
  /** undefined while the confirmations wait for the user */
  decided?: boolean
}

type Item = UserItem | DecisionItem | AssistantItem

const MAX_MESSAGES = 20
const WRITE_TOOLS = new Set([
  'set_region_capacity',
  'set_factor_weight',
  'select_algorithm',
  'generate_schedules',
  'update_generation_settings',
  'create_plugin',
  'set_plugin_enabled',
  'add_grid_sector',
  'update_grid_sector',
  'delete_grid_sector',
  'add_consumer_queue',
  'update_consumer_queue',
  'delete_consumer_queue',
])

function toWire(items: Item[]): WireMessage[] {
  const wire: WireMessage[] = []
  // a cancelled confirmation is not sent on its own; it rides along with the next message the user writes
  let cancelled: ToolRequest[] = []
  for (const item of items) {
    if (item.kind === 'user') {
      const decisions = cancelled.map((r) => ({ id: r.id, approved: false }))
      cancelled = []
      wire.push(decisions.length > 0 ? { role: 'user', text: item.text, decisions } : { role: 'user', text: item.text })
    } else if (item.kind === 'decision')
      wire.push({ role: 'user', decisions: item.toolRequests.map((r) => ({ id: r.id, approved: item.approved })) })
    else {
      if (item.status === 'done' || item.toolRequests.length > 0)
        wire.push({ role: 'assistant', text: item.text, toolRequests: item.toolRequests })
      if (item.decided === false) cancelled = item.toolRequests
    }
  }
  return wire.slice(-MAX_MESSAGES)
}

/** The floating chat button and its panel; it does not exist at all until the AI is configured. */
export function ChatWidget() {
  const available = useChatAvailable()
  const { t } = useTranslation()
  const open = useChatStore((s) => s.open)
  const setOpen = useChatStore((s) => s.setOpen)
  // once opened, the panel stays mounted (hidden when closed), so the conversation survives closing it
  const [everOpened, setEverOpened] = useState(open)
  if (open && !everOpened) setEverOpened(true)

  if (!available) return null

  return (
    <>
      {everOpened && <ChatPanel active={open} onClose={() => setOpen(false)} />}
      <ActionIcon
        className={open ? 'ps-chat-button ps-chat-button-open' : 'ps-chat-button'}
        size={56}
        radius="xl"
        variant="filled"
        aria-label={open ? t('chat.close') : t('chat.open')}
        onClick={() => setOpen(!open)}
      >
        {open ? <IconX size={26} /> : <IconMessageChatbot size={28} />}
      </ActionIcon>
    </>
  )
}

function ChatPanel({ active, onClose }: { active: boolean; onClose: () => void }) {
  const { t, i18n } = useTranslation()
  const role = useSession((s) => s.role)
  const client = useQueryClient()
  const [items, setItems] = useState<Item[]>([])
  // the draft lives in the store so that a page can open the chat with a phrase already typed
  const draft = useChatStore((s) => s.draft)
  const setDraft = useChatStore((s) => s.setDraft)
  const openWith = useChatStore((s) => s.openWith)
  const focusRequest = useChatStore((s) => s.focusRequest)
  const input = useRef<HTMLTextAreaElement>(null)
  const [busy, setBusy] = useState(false)
  const nextId = useRef(1)
  const abort = useRef<AbortController | null>(null)
  const scroller = useRef<HTMLDivElement>(null)

  useEffect(() => () => abort.current?.abort(), [])
  // a conversation belongs to whoever started it: signing in or out starts a new one
  useEffect(() => {
    abort.current?.abort()
    setItems([])
    setBusy(false)
  }, [role])
  // put the cursor at the end of whatever is typed, so the user can just continue the phrase
  useEffect(() => {
    const field = input.current
    if (!field) return
    field.focus()
    field.setSelectionRange(field.value.length, field.value.length)
  }, [focusRequest, active])
  useEffect(() => {
    scroller.current?.scrollTo({ top: scroller.current.scrollHeight })
  }, [items, active])
  // On a phone the chat fills the screen; when the on-screen keyboard opens it shrinks to the visible area
  // (like Telegram) instead of sliding under the keyboard. The CSS reads these two variables.
  useEffect(() => {
    const viewport = window.visualViewport
    if (!viewport || !active) return
    const root = document.documentElement
    const sync = () => {
      root.style.setProperty('--ps-vv-height', `${viewport.height}px`)
      root.style.setProperty('--ps-vv-top', `${viewport.offsetTop}px`)
      scroller.current?.scrollTo({ top: scroller.current.scrollHeight })
    }
    sync()
    viewport.addEventListener('resize', sync)
    viewport.addEventListener('scroll', sync)
    return () => {
      viewport.removeEventListener('resize', sync)
      viewport.removeEventListener('scroll', sync)
      root.style.removeProperty('--ps-vv-height')
      root.style.removeProperty('--ps-vv-top')
    }
  }, [active])

  const patchAssistant = (id: number, change: Partial<AssistantItem>) =>
    setItems((list) => list.map((item) => (item.id === id && item.kind === 'assistant' ? { ...item, ...change } : item)))

  const notifyWriteActions = async (requests: ToolRequest[]) => {
    void client.invalidateQueries()
    for (const request of requests) {
      if (!WRITE_TOOLS.has(request.name)) continue

      if (request.name === 'set_plugin_enabled') {
        try {
          const args = JSON.parse(request.arguments) as { pluginId: string; enabled: boolean }
          const plugin = await client.fetchQuery({
            queryKey: ['plugins', 'one', args.pluginId],
            queryFn: () => api.get<Plugin>(`/api/Plugins/${args.pluginId}`),
          })
          notifyPluginState(localName(plugin.name, i18n.language), args.enabled)
        } catch {
          notifySaved()
        }
      } else if (request.name === 'generate_schedules') {
        notifications.show({ color: 'green', message: t('schedules.generationStarted') })
      } else {
        notifySaved()
      }
    }
  }

  /** Sends the conversation and fills a new assistant message while the answer streams in. */
  const run = async (history: Item[]) => {
    const id = nextId.current++
    setItems([...history, { id, kind: 'assistant', text: '', followUps: [], status: 'streaming', toolRequests: [] }])
    setBusy(true)
    const controller = new AbortController()
    abort.current = controller

    const onEvent = (event: ChatStreamEvent) => {
      if (event.kind === 'Text') patchAssistant(id, { text: event.text ?? '' })
      else if (event.kind === 'Approvals')
        patchAssistant(id, { text: event.text ?? '', status: 'done', toolRequests: event.toolRequests ?? [] })
      else if (event.kind === 'Done') {
        patchAssistant(id, { text: event.text ?? '', followUps: event.followUps ?? [], status: 'done' })
        // the answer after a confirmed change: whatever is on the screen may be out of date now
        const last = history[history.length - 1]
        if (last?.kind === 'decision' && last.approved) {
          void notifyWriteActions(last.toolRequests)
        }
      }
      else patchAssistant(id, { status: 'error', errorCode: event.errorCode ?? 'failed' })
    }

    try {
      await streamChat(i18n.language.startsWith('en') ? 'en' : 'uk', toWire(history), controller.signal, onEvent)
      // a stream that ended without a final event is a broken one
      setItems((list) =>
        list.map((item) =>
          item.id === id && item.kind === 'assistant' && item.status === 'streaming' ? { ...item, status: 'error', errorCode: 'failed' } : item,
        ),
      )
    } catch {
      patchAssistant(id, { status: 'error', errorCode: 'failed' })
    } finally {
      setBusy(false)
    }
  }

  const ask = (text: string) => {
    const trimmed = text.trim()
    if (!trimmed || busy) return
    setDraft('')
    void run([...items, { id: nextId.current++, kind: 'user', text: trimmed }])
  }

  const decide = (assistant: AssistantItem, approved: boolean) => {
    if (busy) return
    if (!approved) {
      // cancelling asks the assistant for nothing: it is only remembered, and goes with the next message
      setItems((list) => list.map((item) => (item.id === assistant.id ? { ...assistant, decided: false } : item)))
      return
    }
    const history = items.map((item) => (item.id === assistant.id ? { ...assistant, decided: approved } : item))
    void run([...history, { id: nextId.current++, kind: 'decision', approved, toolRequests: assistant.toolRequests }])
  }

  const staff = role !== null
  const canCreate = useCanCreateWithAi()
  const lastAssistant = [...items].reverse().find((item): item is AssistantItem => item.kind === 'assistant')

  return (
    <Paper className="ps-chat-panel" shadow="xl" style={active ? undefined : { display: 'none' }}>
      <Group justify="space-between" px="md" py="sm" className="ps-chat-header">
        <Text className="ps-heading">{t('chat.title')}</Text>
        <Group gap="xs">
          {items.length > 0 && (
            <Button variant="subtle" size="compact-sm" disabled={busy} onClick={() => setItems([])}>
              {t('chat.clear')}
            </Button>
          )}
          <ActionIcon variant="subtle" onClick={onClose} aria-label={t('chat.close')}>
            <IconX size={18} />
          </ActionIcon>
        </Group>
      </Group>

      <div className="ps-chat-messages" ref={scroller}>
        {items.length === 0 && (
          <Stack gap="sm">
            <Text size="sm" c="dimmed">
              {staff ? t('chat.emptyStaff') : t('chat.empty')}
            </Text>
            {canCreate && (
              // they only put the start of the phrase in the input; the user finishes and sends it
              <Group gap="xs">
                {(['widget', 'factor', 'solver'] as const).map((kind) => (
                  <Button
                    key={kind}
                    variant="default"
                    size="compact-sm"
                    onClick={() => openWith(t(`chat.examples.${kind}.prompt`))}
                  >
                    {t(`chat.examples.${kind}.label`)}
                  </Button>
                ))}
              </Group>
            )}
          </Stack>
        )}
        <Stack gap="sm">
          {items.map((item) => {
            if (item.kind === 'decision') return null
            if (item.kind === 'user')
              return (
                <div key={item.id} className="ps-chat-user">
                  {item.text}
                </div>
              )
            return (
              <AssistantMessage
                key={item.id}
                item={item}
                busy={busy}
                onDecide={(approved) => decide(item, approved)}
              />
            )
          })}
          {!busy && lastAssistant?.status === 'done' && lastAssistant.followUps.length > 0 && (
            <Group gap="xs">
              {lastAssistant.followUps.map((followUp) => (
                <Button key={followUp} variant="default" size="compact-sm" onClick={() => ask(followUp)}>
                  {followUp}
                </Button>
              ))}
            </Group>
          )}
        </Stack>
      </div>

      <form
        className="ps-chat-input"
        onSubmit={(event) => {
          event.preventDefault()
          ask(draft)
        }}
      >
        <Textarea
          ref={input}
          value={draft}
          onChange={(event) => setDraft(event.currentTarget.value)}
          onKeyDown={(event) => {
            if (event.key === 'Enter' && !event.shiftKey) {
              event.preventDefault()
              ask(draft)
            }
          }}
          placeholder={staff ? t('chat.placeholderStaff') : t('chat.placeholder')}
          autosize
          minRows={1}
          maxRows={4}
          maxLength={2000}
          style={{ flex: 1 }}
        />
        <ActionIcon type="submit" size="lg" variant="filled" disabled={busy || !draft.trim()} aria-label={t('chat.send')}>
          <IconSend size={18} />
        </ActionIcon>
      </form>
    </Paper>
  )
}

function AssistantMessage({
  item,
  busy,
  onDecide,
}: {
  item: AssistantItem
  busy: boolean
  onDecide: (approved: boolean) => void
}) {
  const { t } = useTranslation()

  return (
    <div className="ps-chat-assistant">
      {item.text && <SimpleMarkdown text={item.text} />}
      {item.status === 'streaming' && (
        <Group gap="xs">
          <Loader size="xs" type="dots" />
          <Text size="xs" c="dimmed">
            {t('chat.typing')}
          </Text>
        </Group>
      )}
      {item.status === 'error' && (
        <Text size="sm" c="red.4">
          {t(`chat.errors.${item.errorCode ?? 'failed'}`, { defaultValue: t('chat.errors.failed') })}
        </Text>
      )}
      {item.toolRequests.length > 0 && (
        <Stack gap="xs" className="ps-chat-confirm">
          <Text size="xs" c="dimmed">
            {t('chat.confirmTitle')}
          </Text>
          {item.toolRequests.map((request) => (
            <ToolRequestView key={request.id} request={request} />
          ))}
          {item.decided === undefined ? (
            <Group gap="xs">
              <Button size="compact-sm" disabled={busy} onClick={() => onDecide(true)}>
                {t('chat.confirm')}
              </Button>
              <Button size="compact-sm" variant="default" disabled={busy} onClick={() => onDecide(false)}>
                {t('chat.cancel')}
              </Button>
            </Group>
          ) : (
            <Text size="xs" c={item.decided ? 'teal.4' : 'dimmed'}>
              {item.decided ? t('chat.confirmed') : t('chat.cancelled')}
            </Text>
          )}
        </Stack>
      )}
    </div>
  )
}

function ToolRequestView({ request }: { request: ToolRequest }) {
  const { t, i18n } = useTranslation()
  const [codeModalOpened, setCodeModalOpened] = useState(false)
  let argumentsObject: Record<string, unknown> = {}
  let entries: [string, unknown][] = []
  try {
    // values the assistant left out (null) stay as they are, so they are not shown
    argumentsObject = JSON.parse(request.arguments) as Record<string, unknown>
    entries = Object.entries(argumentsObject).filter(([, value]) => value !== null)
  } catch {
    // unreadable arguments: show only the title
  }
  const pluginId = request.name === 'set_plugin_enabled' && typeof argumentsObject.pluginId === 'string'
    ? argumentsObject.pluginId
    : null
  const plugin = useQuery({
    queryKey: ['plugins', 'one', pluginId],
    queryFn: () => api.get<Plugin>(`/api/Plugins/${pluginId}`),
    enabled: pluginId !== null,
    staleTime: 60_000,
  })
  const isPluginToggle = pluginId !== null && typeof argumentsObject.enabled === 'boolean'
  const actionTitle = isPluginToggle
    ? t(argumentsObject.enabled ? 'plugins.enableAction' : 'plugins.disableAction', {
        name: plugin.data ? localName(plugin.data.name, i18n.language) : t('plugins.info'),
      })
    : t(`chat.tools.${request.name}`, { defaultValue: request.name })

  return (
    <div>
      <Text size="sm" fw={600}>
        {actionTitle}
      </Text>
      {entries.filter(([key]) => !(isPluginToggle && (key === 'pluginId' || key === 'enabled'))).map(([key, value]) =>
        key === 'code' ? (
          // the admin confirms exactly this code, so all of it must be readable in a large modal
          <Stack key={key} gap="xs" mt="xs">
            <Button size="xs" onClick={() => setCodeModalOpened(true)}>
              {t('chat.showCode')}
            </Button>
            <Modal opened={codeModalOpened} onClose={() => setCodeModalOpened(false)} size="90vw" withCloseButton zIndex={500}>
              <Code block className="ps-chat-code" style={{ whiteSpace: 'pre-wrap', wordBreak: 'break-word' }}>
                {String(value)}
              </Code>
            </Modal>
          </Stack>
        ) : (
          <Text key={key} size="xs" c="dimmed">
            {t(`chat.args.${key}`, { defaultValue: key })}:{' '}
            {typeof value === 'boolean' ? t(value ? 'common.yes' : 'common.no') : String(value)}
          </Text>
        ),
      )}
    </div>
  )
}
