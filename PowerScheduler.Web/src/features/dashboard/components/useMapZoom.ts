import { useCallback, useEffect, useRef, useState, type PointerEvent as ReactPointerEvent, type RefObject } from 'react'

interface View {
  /** top-left corner of the visible part, in map units */
  x: number
  y: number
  /** zoom factor: 1 shows the whole map */
  k: number
}

export const MAX_ZOOM = 8
const DRAG_THRESHOLD_PX = 5
const WHEEL_STEP = 1.0015

/**
 * Zoom and pan for an SVG map: dragging, two-finger pinch and +/- buttons (the mouse wheel too). When `enabled` is
 * false the whole map is shown and nothing is intercepted. The visible part is
 * returned as a `viewBox`. Without zoom a finger on the map still scrolls the page; once zoomed in, it pans the map.
 */
export function useMapZoom(svg: RefObject<SVGSVGElement | null>, width: number, height: number, enabled: boolean) {
  const [view, setView] = useState<View>({ x: 0, y: 0, k: 1 })
  const pointers = useRef(new Map<number, { x: number; y: number }>())
  // `distance`: gap between two fingers; `travelled`: how far one finger has moved since it went down
  const gesture = useRef<{ distance: number; travelled: number } | null>(null)
  const justDragged = useRef(false)

  /** Keeps the view inside the map. */
  const clamp = useCallback(
    (v: View): View => {
      const k = Math.min(MAX_ZOOM, Math.max(1, v.k))
      return {
        k,
        x: Math.min(width - width / k, Math.max(0, v.x)),
        y: Math.min(height - height / k, Math.max(0, v.y)),
      }
    },
    [width, height],
  )

  /** Zooms by `factor`, keeping the map point under (`fx`, `fy`) (fractions of the svg box) where it is. */
  const zoomAt = useCallback(
    (factor: number, fx: number, fy: number) =>
      setView((v) => {
        const k = Math.min(MAX_ZOOM, Math.max(1, v.k * factor))
        const px = v.x + (width / v.k) * fx
        const py = v.y + (height / v.k) * fy
        return clamp({ k, x: px - (width / k) * fx, y: py - (height / k) * fy })
      }),
    [clamp, width, height],
  )

  const fractionOf = (clientX: number, clientY: number) => {
    const rect = svg.current?.getBoundingClientRect()
    if (!rect || rect.width === 0) return { fx: 0.5, fy: 0.5 }
    return { fx: (clientX - rect.left) / rect.width, fy: (clientY - rect.top) / rect.height }
  }

  // React registers wheel listeners as passive, so preventing the page scroll needs a native one.
  useEffect(() => {
    const element = svg.current
    if (!enabled || !element) return undefined
    const onWheel = (event: WheelEvent) => {
      event.preventDefault()
      const { fx, fy } = fractionOf(event.clientX, event.clientY)
      zoomAt(Math.pow(WHEEL_STEP, -event.deltaY), fx, fy)
    }
    element.addEventListener('wheel', onWheel, { passive: false })
    return () => element.removeEventListener('wheel', onWheel)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [zoomAt, enabled])

  // leaving the zoomable layout (for example rotating to a wide screen) shows the whole map again
  useEffect(() => {
    if (!enabled) setView({ x: 0, y: 0, k: 1 })
  }, [enabled])

  const onPointerDown = (event: ReactPointerEvent<SVGSVGElement>) => {
    if (!enabled) return
    pointers.current.set(event.pointerId, { x: event.clientX, y: event.clientY })
    const points = [...pointers.current.values()]
    const [first, second] = points
    gesture.current = {
      travelled: 0,
      distance: first && second && points.length === 2 ? Math.hypot(first.x - second.x, first.y - second.y) : 0,
    }
  }

  const onPointerMove = (event: ReactPointerEvent<SVGSVGElement>) => {
    const previous = pointers.current.get(event.pointerId)
    if (!previous || !gesture.current) return
    const rect = event.currentTarget.getBoundingClientRect()
    const current = { x: event.clientX, y: event.clientY }
    pointers.current.set(event.pointerId, current)
    const points = [...pointers.current.values()]

    const [first, second] = points
    if (first && second && points.length === 2) {
      // pinch: zoom around the midpoint of the two fingers
      const distance = Math.hypot(first.x - second.x, first.y - second.y)
      if (gesture.current.distance > 0) {
        const { fx, fy } = fractionOf((first.x + second.x) / 2, (first.y + second.y) / 2)
        zoomAt(distance / gesture.current.distance, fx, fy)
      }
      gesture.current = { travelled: DRAG_THRESHOLD_PX, distance }
      justDragged.current = true
      return
    }

    if (points.length === 1) {
      const dx = current.x - previous.x
      const dy = current.y - previous.y
      // a tap or a click must not turn into a drag
      gesture.current.travelled += Math.hypot(dx, dy)
      if (gesture.current.travelled < DRAG_THRESHOLD_PX) return
      justDragged.current = true
      setView((v) => clamp({ ...v, x: v.x - (dx / rect.width) * (width / v.k), y: v.y - (dy / rect.height) * (height / v.k) }))
    }
  }

  const onPointerEnd = (event: ReactPointerEvent<SVGSVGElement>) => {
    pointers.current.delete(event.pointerId)
    if (pointers.current.size === 0) {
      gesture.current = null
      // the click that follows a drag must not select a region
      window.setTimeout(() => {
        justDragged.current = false
      }, 0)
    }
  }

  /** Put on the svg (capture phase) to swallow the click that ends a drag. */
  const onClickCapture = (event: { stopPropagation: () => void }) => {
    if (justDragged.current) event.stopPropagation()
  }

  return {
    zoom: enabled ? view.k : 1,
    viewBox: enabled ? `${view.x} ${view.y} ${width / view.k} ${height / view.k}` : `0 0 ${width} ${height}`,
    zoomIn: () => zoomAt(1.6, 0.5, 0.5),
    zoomOut: () => zoomAt(1 / 1.6, 0.5, 0.5),
    reset: () => setView({ x: 0, y: 0, k: 1 }),
    handlers: { onPointerDown, onPointerMove, onPointerUp: onPointerEnd, onPointerCancel: onPointerEnd, onClickCapture },
  }
}
