import type { ConsumerQueue } from '@/shared/api/types'

export function queueLabel(queue: ConsumerQueue): string {
  return `#${queue.number} ${queue.name}`
}
