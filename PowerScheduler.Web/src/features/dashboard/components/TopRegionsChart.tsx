import { Text } from '@mantine/core'
import { useTranslation } from 'react-i18next'
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import type { RegionMap } from '@/shared/api/types'
import { outageLoadMw } from '../regionCode'

/** "Київська область" -> "Київська", "Kyiv Oblast" -> "Kyiv". */
function shortRegionName(name: string): string {
  return name.replace(/\s+(область|oblast)\.?$/i, '').trim() || name
}

export function TopRegionsChart({ regions }: { regions: RegionMap[] }) {
  const { t } = useTranslation()
  const data = regions
    .map((r) => ({ name: shortRegionName(r.name), load: Number(outageLoadMw(r).toFixed(1)) }))
    .sort((a, b) => b.load - a.load)
    .slice(0, 8)

  if (data.every((d) => d.load === 0)) {
    return (
      <Text c="dimmed" size="sm">
        {t('dashboard.noData')}
      </Text>
    )
  }

  return (
    <ResponsiveContainer width="100%" height={Math.max(160, data.length * 32)}>
      <BarChart data={data} layout="vertical" margin={{ left: 8, right: 16 }}>
        <CartesianGrid strokeDasharray="3 3" stroke="var(--mantine-color-default-border)" horizontal={false} />
        <XAxis type="number" stroke="var(--mantine-color-dimmed)" fontSize={12} />
        <YAxis type="category" dataKey="name" width={110} stroke="var(--mantine-color-dimmed)" fontSize={12} />
        <Tooltip
          cursor={{ fill: 'var(--mantine-color-default-hover)' }}
          contentStyle={{ background: '#222222', border: 'none', borderRadius: 8 }}
          formatter={(value) => [`${String(value)} ${t('common.mw')}`, t('dashboard.outageLoadMw')]}
        />
        <Bar dataKey="load" fill="#3b82f6" radius={[0, 3, 3, 0]} />
      </BarChart>
    </ResponsiveContainer>
  )
}
