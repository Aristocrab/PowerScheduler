import { Text } from '@mantine/core'
import { useMediaQuery } from '@mantine/hooks'
import { useTranslation } from 'react-i18next'
import { useRegionLabel } from '@/shared/i18n/regionName'
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import type { RegionMap } from '@/shared/api/types'
import { outageLoadMw, outageShare } from '../regionCode'

/** "Київська область" -> "Київська", "Kyiv Oblast" -> "Kyiv". */
function shortRegionName(name: string): string {
  return name.replace(/\s+(область|oblast)\.?$/i, '').trim() || name
}

interface Row {
  name: string
  load: number
  share: number
}

/** Regions with the most queues without power first (by share); equal shares are ordered by outage load. */
export function TopRegionsChart({ regions }: { regions: RegionMap[] }) {
  const { t } = useTranslation()
  const label = useRegionLabel()
  const isMobile = useMediaQuery('(max-width: 48em)') ?? false
  const data: Row[] = regions
    .map((r) => ({
      name: shortRegionName(label(r)),
      load: Number(outageLoadMw(r).toFixed(1)),
      share: Math.round(outageShare(r) * 100),
    }))
    .sort((a, b) => b.share - a.share || b.load - a.load)
    .slice(0, 8)

  if (data.every((d) => d.load === 0 && d.share === 0)) {
    return (
      <Text c="dimmed" size="sm">
        {t('dashboard.noData')}
      </Text>
    )
  }

  return (
    <div className="ps-chart-fill" style={{ height: Math.max(160, data.length * 32) }}>
    <ResponsiveContainer width="100%" height="100%">
      <BarChart data={data} layout="vertical" margin={{ left: 8, right: 16 }}>
        <CartesianGrid strokeDasharray="3 3" stroke="var(--mantine-color-default-border)" horizontal={false} />
        <XAxis type="number" stroke="var(--mantine-color-dimmed)" fontSize={12} />
        <YAxis type="category" dataKey="name" width={110} stroke="var(--mantine-color-dimmed)" fontSize={12} />
        {!isMobile && (
        <Tooltip
          cursor={{ fill: 'var(--mantine-color-default-hover)' }}
          contentStyle={{ background: '#222222', border: 'none', borderRadius: 8 }}
          // Only the values: no series name ("Навантаження відключень") and no separator before them.
          separator=""
          formatter={(value, _name, item) => [
            `${String(value)} ${t('common.mw')} · ${t('dashboard.queuesShareOut', { share: (item.payload as Row).share })}`,
            '',
          ]}
        />
        )}
        <Bar dataKey="load" fill="#3b82f6" radius={[0, 3, 3, 0]} />
      </BarChart>
    </ResponsiveContainer>
    </div>
  )
}
