import { ActionIcon, Box, Group, Paper, Text } from '@mantine/core'
import { useMediaQuery } from '@mantine/hooks'
import { IconMinus, IconPlus, IconZoomReset } from '@tabler/icons-react'
import { useMemo, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useRegionLabel } from '@/shared/i18n/regionName'
import type { RegionMap } from '@/shared/api/types'
import { BANDS, darken, MAP_SEPARATOR, NO_DATA_FILL, regionColour, SELECTED_STROKE } from '../colour'
import { joinRegions, normalizeRegionCode, outageLoadMw, outageShare, totalQueues } from '../regionCode'
import { MAP_HEIGHT, MAP_WIDTH, SHAPES } from '../shapes'
import { MAX_ZOOM, useMapZoom } from './useMapZoom'

interface Props {
  regions: RegionMap[]
  selectedId: string | null
  onSelect: (regionId: string) => void
}

export function UkraineMap({ regions, selectedId, onSelect }: Props) {
  const { t } = useTranslation()
  const label = useRegionLabel()
  const isMobile = useMediaQuery('(max-width: 48em)') ?? false
  const svg = useRef<SVGSVGElement>(null)
  const map = useMapZoom(svg, MAP_WIDTH, MAP_HEIGHT, isMobile)
  const [hoveredId, setHoveredId] = useState<string | null>(null)
  const { matched } = useMemo(() => joinRegions(regions, SHAPES), [regions])
  const hovered = regions.find((r) => r.regionId === hoveredId) ?? null

  // The selected region is drawn last so its outline is not covered by its neighbours.
  const ordered = [...SHAPES].sort((a, b) => {
    const selected = (code: string) => matched.get(normalizeRegionCode(code))?.region.regionId === selectedId
    return Number(selected(a.code)) - Number(selected(b.code))
  })

  return (
    <Box pos="relative" className="ps-map-box">
      <svg
        ref={svg}
        className="ps-map-svg"
        viewBox={map.viewBox}
        role="img"
        aria-label={t('dashboard.regions')}
        // not zoomed: a finger on the map still scrolls the page; zoomed in: it pans the map
        style={{ touchAction: map.zoom > 1 ? 'none' : 'pan-y', userSelect: 'none' }}
        {...map.handlers}
      >
        {ordered.map(({ code, shape }) => {
          const entry = matched.get(normalizeRegionCode(code))
          const isSelected = entry !== undefined && entry.region.regionId === selectedId
          return (
            <path
              key={code}
              d={shape.path}
              fill={entry ? regionColour(outageShare(entry.region)) : NO_DATA_FILL}
              stroke={isSelected ? (entry ? darken(regionColour(outageShare(entry.region))) : SELECTED_STROKE) : MAP_SEPARATOR}
              strokeWidth={(isSelected ? 2 : 1.2) / map.zoom}
              strokeLinejoin="round"
              style={{ cursor: entry ? 'pointer' : 'default', outline: 'none' }}
              onMouseEnter={() => entry && setHoveredId(entry.region.regionId)}
              onMouseLeave={() => setHoveredId(null)}
              onClick={() => entry && onSelect(entry.region.regionId)}
              tabIndex={entry ? 0 : -1}
              onKeyDown={(e) => {
                if (entry && (e.key === 'Enter' || e.key === ' ')) onSelect(entry.region.regionId)
              }}
            >
              <title>{entry ? label(entry.region) : shape.name}</title>
            </path>
          )
        })}
      </svg>

      {isMobile && (
        // Right-anchored: the reset button appears to the left of + and −, so they never move.
        <Group gap={4} pos="absolute" top={8} right={8} wrap="nowrap" className="ps-map-controls">
          {map.zoom > 1 && (
            <ActionIcon variant="default" size="md" aria-label="1:1" onClick={map.reset}>
              <IconZoomReset size={16} />
            </ActionIcon>
          )}
          <ActionIcon variant="default" size="md" aria-label="+" onClick={map.zoomIn} disabled={map.zoom >= MAX_ZOOM}>
            <IconPlus size={16} />
          </ActionIcon>
          <ActionIcon variant="default" size="md" aria-label="-" onClick={map.zoomOut} disabled={map.zoom <= 1}>
            <IconMinus size={16} />
          </ActionIcon>
        </Group>
      )}

      {hovered && !isMobile && (
        <Paper pos="absolute" top={8} left={8} p="xs" shadow="sm" style={{ pointerEvents: 'none' }}>
          <Text fw={600} size="sm">
            {label(hovered)}
          </Text>
          <Text size="xs" c="dimmed">
            {t('dashboard.queuesWithoutPower')}: <span className="ps-mono">{hovered.queuesWithoutPowerNow} / {totalQueues(hovered)}</span>
          </Text>
          <Text size="xs" c="dimmed">
            {t('dashboard.outageLoadMw')}: <span className="ps-mono">{outageLoadMw(hovered).toFixed(1)}</span>
          </Text>
        </Paper>
      )}

      <Group gap={6} pos={{ base: 'static', sm: 'absolute' }} bottom={8} left={8} align="center" mt={{ base: 'xs', sm: 0 }}>
        <Text size="xs" c="dimmed">
          {t('dashboard.legend')}
        </Text>
        {BANDS.map((band) => (
          <Box key={band.colour} title={band.label} style={{ width: 22, height: 8, borderRadius: 4, background: band.colour }} />
        ))}
        <Text size="xs" c="dimmed" className="ps-mono">
          0 → 100%
        </Text>
      </Group>
    </Box>
  )
}
