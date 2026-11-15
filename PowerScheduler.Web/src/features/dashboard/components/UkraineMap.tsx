import { Box, Group, Paper, Text } from '@mantine/core'
import { useId, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { RegionMap } from '@/shared/api/types'
import { ACCENT, hotspotRadius, LEGEND_STOPS, MAP_BASE_FILL, MAP_BASE_STROKE, regionTint } from '../colour'
import { joinRegions, normalizeRegionCode, outageLoadMw, outageShare, totalQueues } from '../regionCode'
import { MAP_HEIGHT, MAP_WIDTH, SHAPES } from '../shapes'

interface Props {
  regions: RegionMap[]
  selectedId: string | null
  onSelect: (regionId: string) => void
}

export function UkraineMap({ regions, selectedId, onSelect }: Props) {
  const { t } = useTranslation()
  const gradientId = useId()
  const [hoveredId, setHoveredId] = useState<string | null>(null)
  const { matched } = useMemo(() => joinRegions(regions, SHAPES), [regions])
  const hovered = regions.find((r) => r.regionId === hoveredId) ?? null
  const maxLoad = Math.max(0, ...[...matched.values()].map((m) => outageLoadMw(m.region)))

  return (
    <Box pos="relative">
      <svg viewBox={`0 0 ${MAP_WIDTH} ${MAP_HEIGHT}`} role="img" aria-label={t('dashboard.regions')} style={{ width: '100%', height: 'auto' }}>
        <defs>
          {/* solid core + soft rings that fade outward */}
          <radialGradient id={gradientId}>
            <stop offset="0%" stopColor="#ffd2b8" stopOpacity="0.95" />
            <stop offset="22%" stopColor={ACCENT} stopOpacity="0.9" />
            <stop offset="55%" stopColor={ACCENT} stopOpacity="0.28" />
            <stop offset="100%" stopColor={ACCENT} stopOpacity="0" />
          </radialGradient>
        </defs>

        {SHAPES.map(({ code, shape }) => {
          const entry = matched.get(normalizeRegionCode(code))
          const isSelected = entry !== undefined && entry.region.regionId === selectedId
          return (
            <g key={code}>
              <path d={shape.path} fill={MAP_BASE_FILL} stroke="none" />
              <path
                d={shape.path}
                fill={entry ? regionTint(outageShare(entry.region)) : 'transparent'}
                stroke={isSelected ? ACCENT : MAP_BASE_STROKE}
                strokeWidth={isSelected ? 2 : 0.8}
                style={{ cursor: entry ? 'pointer' : 'default', transition: 'fill 200ms, stroke 200ms' }}
                onMouseEnter={() => entry && setHoveredId(entry.region.regionId)}
                onMouseLeave={() => setHoveredId(null)}
                onClick={() => entry && onSelect(entry.region.regionId)}
                tabIndex={entry ? 0 : -1}
                onKeyDown={(e) => {
                  if (entry && (e.key === 'Enter' || e.key === ' ')) onSelect(entry.region.regionId)
                }}
              >
                <title>{entry ? entry.region.name : shape.name}</title>
              </path>
            </g>
          )
        })}

        {/* Hotspots sit above the shapes and ignore pointer events so regions stay clickable. */}
        <g style={{ pointerEvents: 'none' }}>
          {SHAPES.map(({ code, shape }) => {
            const entry = matched.get(normalizeRegionCode(code))
            if (!entry) return null
            const load = outageLoadMw(entry.region)
            const radius = hotspotRadius(load, maxLoad)
            if (radius === 0) return null
            const [cx, cy] = shape.centroid
            const intensity = 0.55 + 0.45 * outageShare(entry.region)
            return (
              <g key={code} opacity={intensity}>
                <circle className="ps-pulse" cx={cx} cy={cy} r={radius * 2.1} fill={`url(#${gradientId})`} />
                <circle cx={cx} cy={cy} r={radius * 1.6} fill={`url(#${gradientId})`} />
                <circle cx={cx} cy={cy} r={radius * 0.38} fill="#ffe1cf" />
              </g>
            )
          })}
        </g>
      </svg>

      {hovered && (
        <Paper pos="absolute" top={8} left={8} p="xs" withBorder shadow="sm" style={{ pointerEvents: 'none' }}>
          <Text fw={500} size="sm">
            {hovered.name}
          </Text>
          <Text size="xs" c="dimmed">
            {t('dashboard.queuesWithoutPower')}: <span className="ps-mono">{hovered.queuesWithoutPowerNow} / {totalQueues(hovered)}</span>
          </Text>
          <Text size="xs" c="dimmed">
            {t('dashboard.outageLoadMw')}: <span className="ps-mono">{outageLoadMw(hovered).toFixed(1)}</span>
          </Text>
        </Paper>
      )}

      <Group gap={6} pos="absolute" bottom={8} left={8} align="center">
        <Text size="xs" c="dimmed">
          {t('dashboard.legend')}
        </Text>
        {LEGEND_STOPS.map((stop) => (
          <Box key={stop} style={{ width: 22, height: 8, borderRadius: 2, background: regionTint(stop), border: '1px solid rgba(255,255,255,0.08)' }} />
        ))}
        <Text size="xs" c="dimmed" className="ps-mono">
          0 → 100%
        </Text>
      </Group>
    </Box>
  )
}
