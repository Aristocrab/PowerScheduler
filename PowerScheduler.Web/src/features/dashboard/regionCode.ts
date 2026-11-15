import type { RegionMap } from '@/shared/api/types'

/** `UA-71`, `ua71` and `UA_71` all normalise to `UA71`. */
export function normalizeRegionCode(code: string): string {
  return code.toUpperCase().replace(/[^A-Z0-9]/g, '')
}

export interface RegionJoin<TShape> {
  /** normalised code -> shape */
  matched: Map<string, { region: RegionMap; shape: TShape }>
  /** backend regions that have no shape on the bundled map */
  unmatched: RegionMap[]
}

/** Joins backend regions to map shapes on `Region.Code` (ISO 3166-2:UA). */
export function joinRegions<TShape>(
  regions: RegionMap[],
  shapes: { code: string; shape: TShape }[],
): RegionJoin<TShape> {
  const byCode = new Map(shapes.map((s) => [normalizeRegionCode(s.code), s.shape]))
  const matched: RegionJoin<TShape>['matched'] = new Map()
  const unmatched: RegionMap[] = []
  for (const region of regions) {
    const key = normalizeRegionCode(region.code)
    const shape = byCode.get(key)
    if (shape === undefined) unmatched.push(region)
    else matched.set(key, { region, shape })
  }
  return { matched, unmatched }
}

export function totalQueues(region: RegionMap): number {
  return region.sectors.reduce((sum, sector) => sum + sector.queues.length, 0)
}

export function outageLoadMw(region: RegionMap): number {
  return region.sectors.reduce((sum, sector) => sum + Number(sector.outageLoadMw), 0)
}

/** Share of the region's queues that are without power now, 0..1. */
export function outageShare(region: RegionMap): number {
  const total = totalQueues(region)
  return total === 0 ? 0 : region.queuesWithoutPowerNow / total
}
