import { create } from 'zustand'

const STORAGE_KEY = 'ps.hiddenWidgets'
const KPI_KEYS = ['builtin:kpi-without-power', 'builtin:kpi-regions', 'builtin:kpi-queues']

function read(): string[] {
  try {
    const parsed: unknown = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '[]')
    const keys = Array.isArray(parsed) ? parsed.filter((key): key is string => typeof key === 'string') : []
    // the key figures used to be one widget; whoever switched it off has all three off
    return keys.flatMap((key) => (key === 'builtin:kpi' ? KPI_KEYS : [key]))
  } catch {
    return []
  }
}

function write(keys: string[]) {
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(keys))
  } catch {
    // storage unavailable: the choice just will not survive a reload
  }
}

interface HiddenWidgetsState {
  /** What the person switched off. A widget that is not in the list is shown, so new ones appear by themselves. */
  hidden: string[]
  setVisible: (key: string, visible: boolean) => void
}

export const useHiddenWidgets = create<HiddenWidgetsState>((set, get) => ({
  hidden: read(),
  setVisible: (key, visible) => {
    const rest = get().hidden.filter((hiddenKey) => hiddenKey !== key)
    const hidden = visible ? rest : [...rest, key]
    write(hidden)
    set({ hidden })
  },
}))
