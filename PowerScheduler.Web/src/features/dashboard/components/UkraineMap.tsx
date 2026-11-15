import { Box, Group, Paper, Text } from '@mantine/core'
import { useId, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { RegionMap } from '@/shared/api/types'
import { ACCENT, hotspotRadius, LEGEND_STOPS, MAP_SEPARATOR, NO_DATA_GRADIENT, regionGradient } from '../colour'
import { joinRegions, normalizeRegionCode, outageLoadMw, outageShare, totalQueues } from '../regionCode'
import { MAP_HEIGHT, MAP_WIDTH, SHAPES } from '../shapes'

interface Props {
  regions: RegionMap[]
  selectedId: string | null
  onSelect: (regionId: string) => void
}

export function UkraineMap({ regions, selectedId, onSelect }: Props) {
  const { t } = useTranslation()
  const uid = useId()
  const [hoveredId, setHoveredId] = useState<string | null>(null)
  const { matched } = useMemo(() => joinRegions(regions, SHAPES), [regions])
  const hovered = regions.find((r) => r.regionId === hoveredId) ?? null
  const maxLoad = Math.max(0, ...[...matched.values()].map((m) => outageLoadMw(m.region)))
  const glowId = `${uid}-glow`
  const fillId = (code: string) => `${uid}-fill-${normalizeRegionCode(code)}`

  // The selected region is drawn last so its outline is not covered by its neighbours.
  const ordered = [...SHAPES].sort((a, b) => {
    const selected = (code: string) => matched.get(normalizeRegionCode(code))?.region.regionId === selectedId
    return Number(selected(a.code)) - Number(selected(b.code))
  })

  return (
    <Box pos="relative">
      <svg viewBox={`0 0 ${MAP_WIDTH} ${MAP_HEIGHT}`} role="img" aria-label={t('dashboard.regions')} style={{ width: '100%', height: 'auto' }}>
        <defs>
          {/* hotspot: solid core + soft rings that fade outward */}
          <radialGradient id={glowId}>
            <stop offset="0%" stopColor="#dbeafe" stopOpacity="0.95" />
            <stop offset="22%" stopColor={ACCENT} stopOpacity="0.9" />
            <stop offset="55%" stopColor={ACCENT} stopOpacity="0.28" />
            <stop offset="100%" stopColor={ACCENT} stopOpacity="0" />
          </radialGradient>
          {/* one small blue-to-blue gradient per oblast */}
          {SHAPES.map(({ code }) => {
            const entry = matched.get(normalizeRegionCode(code))
            const [from, to] = entry ? regionGradient(outageShare(entry.region)) : NO_DATA_GRADIENT
            return (
              <linearGradient key={code} id={fillId(code)} x1="0" y1="0" x2="1" y2="1">
                <stop offset="0%" stopColor={from} />
                <stop offset="100%" stopColor={to} />
              </linearGradient>
            )
          })}
        </defs>

        {ordered.map(({ code, shape }) => {
          const entry = matched.get(normalizeRegionCode(code))
          const isSelected = entry !== undefined && entry.region.regionId === selectedId
          return (
            <path
              key={code}
              d={shape.path}
              fill={`url(#${fillId(code)})`}
              stroke={isSelected ? '#bfdbfe' : MAP_SEPARATOR}
              strokeWidth={isSelected ? 2 : 1.2}
              strokeLinejoin="round"
              style={{ cursor: entry ? 'pointer' : 'default', transition: 'stroke 150ms', outline: 'none' }}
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
          )
        })}

        {/* Hotspots sit above the shapes and ignore pointer events so regions stay clickable. */}
        <g style={{ pointerEvents: 'none' }}>
          {SHAPES.map(({ code, shape }) => {
            const entry = matched.get(normalizeRegionCode(code))
            if (!entry) return null
            const radius = hotspotRadius(outageLoadMw(entry.region), maxLoad)
            if (radius === 0) return null
            const [cx, cy] = shape.centroid
            return (
              <g key={code} opacity={0.55 + 0.45 * outageShare(entry.region)}>
                <circle className="ps-pulse" cx={cx} cy={cy} r={radius * 2.1} fill={`url(#${glowId})`} />
                <circle cx={cx} cy={cy} r={radius * 1.6} fill={`url(#${glowId})`} />
                <circle cx={cx} cy={cy} r={radius * 0.38} fill="#dbeafe" />
              </g>
            )
          })}
        </g>
      </svg>

      {hovered && (
        <Paper pos="absolute" top={8} left={8} p="xs" shadow="sm" style={{ pointerEvents: 'none' }}>
          <Text fw={600} size="sm">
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
        {LEGEND_STOPS.map((stop) => {
          const [from, to] = regionGradient(stop)
          return <Box key={stop} style={{ width: 22, height: 8, borderRadius: 4, background: `linear-gradient(135deg, ${from}, ${to})` }} />
        })}
        <Text size="xs" c="dimmed" className="ps-mono">
          0 → 100%
        </Text>
      </Group>
    </Box>
  )
}
