import { Box, Group, Paper, Text } from '@mantine/core'
import { useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { RegionMap } from '@/shared/api/types'
import { LEGEND_STOPS, NO_DATA_FILL, shareColour } from '../colour'
import { joinRegions, normalizeRegionCode, outageLoadMw, outageShare, totalQueues } from '../regionCode'
import { MAP_HEIGHT, MAP_WIDTH, SHAPES } from '../shapes'

const WIDTH = MAP_WIDTH
const HEIGHT = MAP_HEIGHT

interface Props {
  regions: RegionMap[]
  selectedId: string | null
  onSelect: (regionId: string) => void
}

export function UkraineMap({ regions, selectedId, onSelect }: Props) {
  const { t } = useTranslation()
  const [hoveredId, setHoveredId] = useState<string | null>(null)
  const { matched } = useMemo(() => joinRegions(regions, SHAPES), [regions])
  const hovered = regions.find((r) => r.regionId === hoveredId) ?? null
  const matchedKeys = new Set(matched.keys())

  return (
    <Box pos="relative">
      <svg viewBox={`0 0 ${WIDTH} ${HEIGHT}`} role="img" aria-label={t('dashboard.regions')} style={{ width: '100%', height: 'auto' }}>
        {SHAPES.map(({ code, shape }) => {
          const key = normalizeRegionCode(code)
          const entry = matched.get(key)
          const isSelected = entry !== undefined && entry.region.regionId === selectedId
          return (
            <path
              key={code}
              d={shape.path}
              fill={entry ? shareColour(outageShare(entry.region)) : NO_DATA_FILL}
              stroke={isSelected ? 'var(--mantine-color-white)' : 'var(--mantine-color-body)'}
              strokeWidth={isSelected ? 2.5 : 1}
              style={{ cursor: entry ? 'pointer' : 'default', transition: 'fill 200ms' }}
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
      </svg>

      {hovered && matchedKeys.has(normalizeRegionCode(hovered.code)) && (
        <Paper pos="absolute" top={8} left={8} p="xs" withBorder shadow="sm" style={{ pointerEvents: 'none' }}>
          <Text fw={600} size="sm">
            {hovered.name}
          </Text>
          <Text size="xs" c="dimmed">
            {t('dashboard.queuesWithoutPower')}: {hovered.queuesWithoutPowerNow} / {totalQueues(hovered)}
          </Text>
          <Text size="xs" c="dimmed">
            {t('dashboard.outageLoadMw')}: {outageLoadMw(hovered).toFixed(1)}
          </Text>
        </Paper>
      )}

      <Group gap={6} pos="absolute" bottom={8} left={8} align="center">
        <Text size="xs" c="dimmed">
          {t('dashboard.legend')}
        </Text>
        {LEGEND_STOPS.map((stop) => (
          <Box key={stop} style={{ width: 22, height: 10, borderRadius: 2, background: shareColour(stop) }} />
        ))}
        <Text size="xs" c="dimmed">
          0 → 100%
        </Text>
      </Group>
    </Box>
  )
}
