import { readRefreshToken, useSession } from '@/shared/auth/session'
import type { TokenResponse } from './types'

export class ApiError extends Error {
  readonly status: number
  readonly title: string
  /** Field name (camelCase) -> messages, from ValidationProblemDetails */
  readonly fieldErrors: Record<string, string[]>

  constructor(status: number, title: string, detail: string | undefined, fieldErrors: Record<string, string[]>) {
    super(detail ?? title)
    this.status = status
    this.title = title
    this.fieldErrors = fieldErrors
  }
}

type Query = Record<string, string | number | boolean | null | undefined>

function buildUrl(path: string, query?: Query): string {
  if (!query) return path
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(query)) {
    if (value !== undefined && value !== null && value !== '') params.set(key, String(value))
  }
  const qs = params.toString()
  return qs ? `${path}?${qs}` : path
}

let refreshing: Promise<boolean> | null = null

/** Single-flight refresh: concurrent 401s share one refresh call. */
function refreshSession(): Promise<boolean> {
  refreshing ??= (async () => {
    const refreshToken = readRefreshToken()
    if (!refreshToken) return false
    try {
      const response = await fetch('/api/Auth/refresh', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ refreshToken }),
      })
      if (!response.ok) return false
      useSession.getState().setSession((await response.json()) as TokenResponse)
      return true
    } catch {
      return false
    } finally {
      refreshing = null
    }
  })()
  return refreshing
}

async function toError(response: Response): Promise<ApiError> {
  let title = response.statusText
  let detail: string | undefined
  const fieldErrors: Record<string, string[]> = {}
  try {
    const body = (await response.json()) as {
      title?: string
      detail?: string
      errors?: Record<string, string[]>
    }
    title = body.title ?? title
    detail = body.detail
    for (const [key, messages] of Object.entries(body.errors ?? {})) {
      fieldErrors[key.charAt(0).toLowerCase() + key.slice(1)] = messages
    }
  } catch {
    // non-JSON error body: keep the status text
  }
  return new ApiError(response.status, title, detail, fieldErrors)
}

async function send(path: string, init: RequestInit, retry: boolean): Promise<Response> {
  const headers = new Headers(init.headers)
  const token = useSession.getState().accessToken
  if (token) headers.set('Authorization', `Bearer ${token}`)
  const response = await fetch(path, { ...init, headers })

  if (response.status === 401 && retry && (token || readRefreshToken())) {
    // 401 -> refresh once and retry; a failed refresh drops the session.
    if (await refreshSession()) return send(path, init, false)
    useSession.getState().clear()
  }
  return response
}

interface RequestOptions {
  query?: Query
  body?: unknown
  form?: FormData
}

async function request<T>(method: string, path: string, options: RequestOptions = {}): Promise<T> {
  const init: RequestInit = { method }
  if (options.form) {
    init.body = options.form
  } else if (options.body !== undefined) {
    init.headers = { 'Content-Type': 'application/json' }
    init.body = JSON.stringify(options.body)
  }
  const response = await send(buildUrl(path, options.query), init, true)
  if (!response.ok) throw await toError(response)
  if (response.status === 204) return undefined as T
  return (await response.json()) as T
}

async function download(path: string): Promise<Blob> {
  const response = await send(path, { method: 'GET' }, true)
  if (!response.ok) throw await toError(response)
  return response.blob()
}

/** POSTs JSON and returns the raw response so the caller can read a streamed body (with the same sign-in and refresh as the rest of the API). */
export function postStream(path: string, body: unknown, signal: AbortSignal): Promise<Response> {
  return send(
    path,
    { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body), signal },
    true,
  )
}

export const api = {
  get: <T>(path: string, query?: Query) => request<T>('GET', path, { query }),
  post: <T>(path: string, body?: unknown) => request<T>('POST', path, { body }),
  put: <T>(path: string, body?: unknown) => request<T>('PUT', path, { body }),
  delete: (path: string) => request<void>('DELETE', path),
  upload: <T>(path: string, form: FormData) => request<T>('POST', path, { form }),
  download,
}

export async function login(username: string, password: string): Promise<TokenResponse> {
  const response = await fetch('/api/Auth/login', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ username, password }),
  })
  if (!response.ok) throw await toError(response)
  const tokens = (await response.json()) as TokenResponse
  useSession.getState().setSession(tokens)
  return tokens
}

/** Restores the session from the stored refresh token on page load. */
export async function restoreSession(): Promise<void> {
  if (!readRefreshToken()) {
    useSession.getState().markReady()
    return
  }
  if (!(await refreshSession())) useSession.getState().clear()
}
