import { geoMercator, geoPath } from 'd3-geo'
import type { Feature, FeatureCollection, Geometry } from 'geojson'
import { feature } from 'topojson-client'
import type { GeometryCollection, Topology } from 'topojson-specification'
import topologyJson from './data/ukraine.topo.json'

interface ShapeProps {
  code: string
  name: string
}

export interface MapShape {
  path: string
  name: string
  /** Projected centroid [x, y] in map coordinates, used to place outage hotspots. */
  centroid: [number, number]
}

export const MAP_WIDTH = 800
export const MAP_HEIGHT = 540

const topology = topologyJson as unknown as Topology

const collection = feature(topology, topology.objects.regions as GeometryCollection<ShapeProps>) as FeatureCollection<
  Geometry,
  ShapeProps
>

const pathOf = geoPath(geoMercator().fitSize([MAP_WIDTH, MAP_HEIGHT], collection))

/** Bundled Ukraine shapes keyed by ISO 3166-2:UA code. */
export const SHAPES: { code: string; shape: MapShape }[] = collection.features.map(
  (f: Feature<Geometry, ShapeProps>) => ({
    code: f.properties.code,
    shape: { path: pathOf(f) ?? '', name: f.properties.name, centroid: pathOf.centroid(f) },
  }),
)
