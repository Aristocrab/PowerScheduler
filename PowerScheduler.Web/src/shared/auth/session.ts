import { create } from 'zustand'
import type { TokenResponse, UserRole } from '@/shared/api/types'

const REFRESH_KEY = 'ps.refreshToken'

export function readRefreshToken(): string | null {
  try {
    return localStorage.getItem(REFRESH_KEY)
  } catch {
    return null
  }
}

function writeRefreshToken(token: string | null) {
  try {
    if (token) localStorage.setItem(REFRESH_KEY, token)
    else localStorage.removeItem(REFRESH_KEY)
  } catch {
    // storage unavailable: the session just will not survive a reload
  }
}

interface SessionState {
  accessToken: string | null
  username: string | null
  role: UserRole | null
  /** false until the first refresh attempt on page load has finished */
  ready: boolean
  setSession: (tokens: TokenResponse) => void
  clear: () => void
  markReady: () => void
}

// The access token lives in memory only; the refresh token is persisted for 14 days.
export const useSession = create<SessionState>((set) => ({
  accessToken: null,
  username: null,
  role: null,
  ready: readRefreshToken() === null,
  setSession: (tokens) => {
    writeRefreshToken(tokens.refreshToken)
    set({ accessToken: tokens.accessToken, username: tokens.username, role: tokens.role, ready: true })
  },
  clear: () => {
    writeRefreshToken(null)
    set({ accessToken: null, username: null, role: null, ready: true })
  },
  markReady: () => set({ ready: true }),
}))

export function isModerator(role: UserRole | null): boolean {
  return role === 'Moderator' || role === 'Admin'
}

export function isAdmin(role: UserRole | null): boolean {
  return role === 'Admin'
}
