import { useEffect, useRef, useState } from 'react'

const MIN_THUMB = 32

/**
 * The scrollbar of the page content (the main area, which is what scrolls here, not the window), drawn on top of the
 * content so it takes no room; the browser's own one is hidden on screens with a mouse. It looks like the thin
 * scrollbar Firefox shows, in the theme colours. On a touch screen the browser's own overlay scrollbar stays.
 */
export function PageScrollbar({ target }: { target: HTMLElement | null }) {
  const thumb = useRef<HTMLDivElement>(null)
  const [dragging, setDragging] = useState(false)
  const [visible, setVisible] = useState(false)

  useEffect(() => {
    if (!target) return
    const root = target
    const place = () => {
      const element = thumb.current
      const viewport = root.clientHeight
      const total = root.scrollHeight
      const scrollable = total > viewport + 1
      setVisible(scrollable)
      if (!element || !scrollable) return
      const height = Math.max(MIN_THUMB, (viewport / total) * viewport)
      const top = (root.scrollTop / (total - viewport)) * (viewport - height)
      element.style.height = `${height}px`
      element.style.transform = `translateY(${top}px)`
    }

    place()
    root.addEventListener('scroll', place, { passive: true })
    // the content grows and shrinks as data arrives and panels open; a new page replaces the content element
    const observer = new ResizeObserver(place)
    const watchContent = () => {
      observer.disconnect()
      observer.observe(root)
      for (const child of Array.from(root.children)) observer.observe(child)
      place()
    }
    watchContent()
    const mutations = new MutationObserver(watchContent)
    mutations.observe(root, { childList: true })
    return () => {
      root.removeEventListener('scroll', place)
      observer.disconnect()
      mutations.disconnect()
    }
  }, [target])

  const startDrag = (event: React.PointerEvent<HTMLDivElement>) => {
    if (!target) return
    const root = target
    const element = event.currentTarget
    element.setPointerCapture(event.pointerId)
    const startY = event.clientY
    const startScroll = root.scrollTop
    setDragging(true)

    const move = (moveEvent: PointerEvent) => {
      const viewport = root.clientHeight
      const total = root.scrollHeight
      const height = Math.max(MIN_THUMB, (viewport / total) * viewport)
      const track = viewport - height
      if (track <= 0) return
      root.scrollTop = startScroll + ((moveEvent.clientY - startY) / track) * (total - viewport)
    }
    const stop = () => {
      setDragging(false)
      element.removeEventListener('pointermove', move)
      element.removeEventListener('pointerup', stop)
      element.removeEventListener('pointercancel', stop)
    }
    element.addEventListener('pointermove', move)
    element.addEventListener('pointerup', stop)
    element.addEventListener('pointercancel', stop)
  }

  if (!visible) return null

  return (
    <div className="ps-page-scrollbar" aria-hidden="true">
      <div ref={thumb} className="ps-page-scrollbar-thumb" data-dragging={dragging || undefined} onPointerDown={startDrag} />
    </div>
  )
}
