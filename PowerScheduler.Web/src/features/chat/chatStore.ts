import { create } from 'zustand'

interface ChatState {
  open: boolean
  /** the text in the input box; other parts of the app can fill it in for the user */
  draft: string
  /** goes up every time a page fills the draft, so the input box knows to take focus */
  focusRequest: number
  setOpen: (open: boolean) => void
  setDraft: (draft: string) => void
  /** opens the chat with a phrase already typed for the user, who finishes and sends it */
  openWith: (draft: string) => void
}

export const useChatStore = create<ChatState>((set) => ({
  open: false,
  draft: '',
  focusRequest: 0,
  setOpen: (open) => set({ open }),
  setDraft: (draft) => set({ draft }),
  openWith: (draft) => set((state) => ({ open: true, draft, focusRequest: state.focusRequest + 1 })),
}))
