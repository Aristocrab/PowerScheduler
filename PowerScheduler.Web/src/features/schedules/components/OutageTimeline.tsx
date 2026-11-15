import { Text, Tooltip } from '@mantine/core'
import { DateTime } from 'luxon'
import { useEffect, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import type { ConsumerQueue, ScheduleDetails, ScheduleSlot } from '@/shared/api/types'
import { formatTime, parseInstant } from '@/shared/time'
import { queueLabel } from '../queueLabel'

const HOUR_MS = 3_600_000
const LABEL_EVERY_HOURS = 3

const ms = (iso: string) => parseInstant(iso).toMillis()

/**
 * A day as one chart: a row per queue with its outages as bars on a shared time axis, and a bottom row with
 * the load that is off in each hour, summed over all queues.
 */
export function OutageTimeline({ schedule, queues }: { schedule: ScheduleDetails; queues: ConsumerQueue[] }) {
  const { t, i18n } = useTranslation()
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), 60_000)
    return () => window.clearInterval(timer)
  }, [])

  const start = ms(schedule.startsAt)
  const end = ms(schedule.endsAt)
  const span = end - start
  const hours = Math.max(1, Math.round(span / HOUR_MS))
  const pct = (time: number) => `${(((time - start) / span) * 100).toFixed(3)}%`

  const rows = [...queues].sort((a, b) => a.number - b.number)

  if (rows.length === 0 || schedule.slots.length === 0) {
    return (
      <Text c="dimmed" size="sm">
        {rows.length === 0 ? t('schedules.noQueues') : t('schedules.noOutages')}
      </Text>
    )
  }

  const byQueue = new Map<string, ScheduleSlot[]>()
  for (const slot of schedule.slots) {
    byQueue.set(slot.queueId, [...(byQueue.get(slot.queueId) ?? []), slot])
  }

  // the load that is off in each hour, weighted by how much of the hour the outage covers
  const perHour = Array.from({ length: hours }, (_, h) => {
    const from = start + h * HOUR_MS
    const to = from + HOUR_MS
    return schedule.slots.reduce((sum, slot) => {
      const overlap = Math.min(to, ms(slot.endsAt)) - Math.max(from, ms(slot.startsAt))
      return overlap > 0 ? sum + (Number(slot.loadMw) * overlap) / HOUR_MS : sum
    }, 0)
  })
  const totalLoad = rows.reduce((sum, q) => sum + Number(q.loadMw), 0)
  const scale = Math.max(totalLoad, ...perHour, 1)
  const peak = Math.max(...perHour)

  const showNow = now >= start && now < end
  const startTime = parseInstant(schedule.startsAt)
  const hourLabel = (h: number) => `${String(startTime.plus({ hours: h }).hour).padStart(2, '0')}:00`
  const ticks = Array.from({ length: Math.ceil(hours / LABEL_EVERY_HOURS) }, (_, i) => i * LABEL_EVERY_HOURS)

  return (
    <div className="ps-tl-scroll">
      <div className="ps-tl" style={{ ['--hours' as string]: hours }}>
        <div />
        <div className="ps-tl-axis">
          {ticks.map((h) => (
            <span key={h} className="ps-tl-tick ps-mono" style={{ left: pct(start + h * HOUR_MS) }}>
              {hourLabel(h)}
            </span>
          ))}
        </div>

        {rows.map((queue) => (
          <Row key={queue.id} label={queueLabel(queue)} detail={`${Number(queue.loadMw).toFixed(1)} ${t('common.mw')}`}>
            {(byQueue.get(queue.id) ?? []).map((slot) => {
              const from = ms(slot.startsAt)
              const to = ms(slot.endsAt)
              return (
                <Tooltip
                  key={slot.id}
                  label={`${formatTime(slot.startsAt, i18n.language)} – ${formatTime(slot.endsAt, i18n.language)} · ${Number(slot.loadMw).toFixed(1)} ${t('common.mw')}`}
                >
                  <div
                    className={queue.priority === 'Critical' ? 'ps-tl-bar ps-tl-bar-critical' : 'ps-tl-bar'}
                    style={{ left: pct(from), width: `${(((to - from) / span) * 100).toFixed(3)}%` }}
                  />
                </Tooltip>
              )
            })}
          </Row>
        ))}

        <div className="ps-tl-label ps-tl-total-gap">
          <span>{t('schedules.total')}</span>
          <span className="ps-mono ps-tl-detail">{t('schedules.peak', { mw: peak.toFixed(1) })}</span>
        </div>
        <div className="ps-tl-track ps-tl-total ps-tl-total-gap">
          {perHour.map((load, h) => (
            <Tooltip key={h} label={`${hourLabel(h)} · ${load.toFixed(1)} ${t('common.mw')}`}>
              <div
                className="ps-tl-cell"
                style={{
                  left: pct(start + h * HOUR_MS),
                  width: `${(100 / hours).toFixed(3)}%`,
                  opacity: load === 0 ? 0.08 : 0.25 + 0.75 * (load / scale),
                }}
              />
            </Tooltip>
          ))}
        </div>

        {showNow && (
          <div className="ps-tl-now-wrap">
            <div className="ps-tl-now" style={{ left: pct(now) }}>
              <span className="ps-mono">{DateTime.fromMillis(now).toFormat('HH:mm')}</span>
            </div>
          </div>
        )}
      </div>
    </div>
  )
}

function Row({ label, detail, children }: { label: string; detail: string; children: ReactNode }) {
  return (
    <>
      <div className="ps-tl-label">
        <span>{label}</span>
        <span className="ps-mono ps-tl-detail">{detail}</span>
      </div>
      <div className="ps-tl-track">{children}</div>
    </>
  )
}
