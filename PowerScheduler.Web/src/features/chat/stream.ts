import { postStream } from '@/shared/api/http'

export interface ToolRequest {
  id: string
  name: string
  /** JSON object */
  arguments: string
}

export interface Decision {
  id: string
  approved: boolean
}

/** One message as the server expects it (it keeps no conversation of its own). */
export interface WireMessage {
  role: 'user' | 'assistant'
  text?: string
  toolRequests?: ToolRequest[]
  decisions?: Decision[]
}

export interface ChatStreamEvent {
  kind: 'Text' | 'Approvals' | 'Done' | 'Error'
  text?: string | null
  followUps?: string[] | null
  toolRequests?: ToolRequest[] | null
  errorCode?: string | null
}

/**
 * Sends the conversation and reports every server-sent event while the answer streams in.
 * Resolves when the stream ends; failures before the stream starts are reported as an Error event.
 */
export async function streamChat(
  language: string,
  messages: WireMessage[],
  signal: AbortSignal,
  onEvent: (event: ChatStreamEvent) => void,
): Promise<void> {
  let response: Response
  try {
    response = await postStream('/api/Chat/stream', { language, messages }, signal)
  } catch (error) {
    if (signal.aborted) return
    onEvent({ kind: 'Error', errorCode: 'failed' })
    throw error
  }

  if (!response.ok || !response.body) {
    onEvent({ kind: 'Error', errorCode: response.status === 429 ? 'rate-limited' : 'failed' })
    return
  }

  const reader = response.body.pipeThrough(new TextDecoderStream()).getReader()
  let buffer = ''
  for (;;) {
    const { done, value } = await reader.read()
    if (done) break
    buffer += value
    // events are separated by an empty line; the last piece may still be incomplete
    const parts = buffer.split('\n\n')
    buffer = parts.pop() ?? ''
    for (const part of parts) {
      const data = part
        .split('\n')
        .filter((line) => line.startsWith('data:'))
        .map((line) => line.slice(5).trimStart())
        .join('\n')
      if (data) onEvent(JSON.parse(data) as ChatStreamEvent)
    }
  }
}
