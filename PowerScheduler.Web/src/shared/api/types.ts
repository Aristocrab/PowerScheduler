// Wire types of the PowerScheduler WebApi. NodaTime values arrive as strings,
// enums as their names (JsonStringEnumConverter). Parse them only in `shared/time`.

export type Iso = string // Instant, e.g. 2026-11-15T11:45:14.2339Z
export type IsoDate = string // LocalDate, e.g. 2026-11-15
export type LocalTimeString = string // NodaTime LocalTime, e.g. 00:05:00

/** A name in both supported languages. */
export interface LocalizedName {
  uk: string
  en: string
}
export type DurationString = string // NodaTime Duration, e.g. 1:30:00 (H:mm:ss, hours may exceed 24)

export type UserRole = 'Moderator' | 'Admin'
export type ConsumerPriority = 'Low' | 'Normal' | 'High' | 'Critical'
export type ScheduleStatus = 'Draft' | 'Published'
export type CalculationStatus = 'Pending' | 'Running' | 'Succeeded' | 'Failed'

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export interface TokenResponse {
  accessToken: string
  accessTokenExpiresAt: Iso
  refreshToken: string
  refreshTokenExpiresAt: Iso
  username: string
  role: UserRole
}

export interface Region {
  id: string
  name: string
  code: string
  createdAt: Iso
  updatedAt: Iso
}
export interface RegionDetails extends Region {
  gridSectors: GridSector[]
}
export interface GridSector {
  id: string
  regionId: string
  name: string
  capacityMw: number
}
export interface ConsumerQueue {
  id: string
  regionId: string
  gridSectorId: string
  number: number
  name: string
  priority: ConsumerPriority
  loadMw: number
}

export interface Overview {
  generatedAt: Iso
  regionCount: number
  gridSectorCount: number
  consumerQueueCount: number
  queuesWithoutPowerNow: number
  enabledFactorCount: number
  availableSolverCount: number
}
export interface QueueStatus {
  queueId: string
  number: number
  name: string
  priority: ConsumerPriority
  loadMw: number
  isOutageNow: boolean
  currentOutageEndsAt?: Iso | null
  nextOutageStartsAt?: Iso | null
}
export interface SectorMap {
  id: string
  name: string
  capacityMw: number
  outageLoadMw: number
  queues: QueueStatus[]
}
export interface RegionMap {
  regionId: string
  name: string
  code: string
  generatedAt: Iso
  queuesWithoutPowerNow: number
  sectors: SectorMap[]
}

/** The plugin that provides a factor or an algorithm. */
export interface PluginRef {
  id: string
  name: LocalizedName
  isBuiltIn: boolean
  enabled: boolean
}

export interface Factor {
  id: string
  key: string
  name: LocalizedName
  weight: { value: number; enabled: boolean; updatedAt: Iso }
  plugin?: PluginRef | null
}

export interface Algorithm {
  key: string
  name: LocalizedName
  plugin?: PluginRef | null
  /** false when the plugin that provides it is switched off */
  available: boolean
  isActive: boolean
}

export interface RegionCapacity {
  regionId: string
  name: string
  code: string
  totalLoadMw: number
  capacityMw?: number | null
  deficitMw?: number | null
}

export interface Settings {
  dailyGenerationTime: LocalTimeString
  horizonDays: number
  slotLengthMinutes: number
  autoGenerationEnabled: boolean
  allowCriticalCuts: boolean
  aiBaseUrl?: string | null
  aiModel?: string | null
  aiApiKeyConfigured: boolean
}
export interface Schedule {
  id: string
  regionId: string
  name: string
  startsAt: Iso
  endsAt: Iso
  status: ScheduleStatus
  publishedAt?: Iso | null
}
export interface ScheduleSlot {
  id: string
  queueId: string
  gridSectorId: string
  startsAt: Iso
  endsAt: Iso
  loadMw: number
}
export interface ScheduleDetails extends Schedule {
  slots: ScheduleSlot[]
}

export interface Calculation {
  id: string
  regionId: string
  solverKey: string
  slotLength: DurationString
  status: CalculationStatus
  resultSlotCount: number
  warnings: string[]
  error?: string | null
  createdAt: Iso
  startedAt?: Iso | null
  finishedAt?: Iso | null
}

export interface Plugin {
  id: string
  fileName: string
  name: LocalizedName
  version: string
  enabled: boolean
  isBuiltIn: boolean
  loaded: boolean
  loadError?: string | null
  factorKeys: string[]
  solverKeys: string[]
  widgetCount: number
  createdAt: Iso
  updatedAt: Iso
}
export interface User {
  id: string
  username: string
  role: UserRole
  isActive: boolean
  createdAt: Iso
}

/** A dashboard widget a plugin provides. */
export interface WidgetDescriptor {
  key: string
  title: LocalizedName
  /** `small` is a compact card in the row of key figures. */
  size: 'half' | 'full' | 'small'
  pluginId: string
  pluginName: LocalizedName
}

export interface WidgetContent {
  kind: 'stat' | 'table' | 'bars' | 'text'
  label?: string | null
  value?: string | null
  hint?: string | null
  tone?: 'normal' | 'good' | 'warning' | 'alert' | null
  columns?: string[] | null
  rows?: string[][] | null
  bars?: { label: string; value: number }[] | null
  unit?: string | null
  text?: string | null
  items?: string[] | null
}

export interface WidgetData {
  key: string
  status: 'ok' | 'error'
  content?: WidgetContent | null
}

export type PluginSettingType = 'text' | 'number' | 'toggle' | 'select' | 'secret'

export interface PluginSettingField {
  key: string
  label: LocalizedName
  description?: LocalizedName | null
  type: PluginSettingType
  required: boolean
  min?: number | null
  max?: number | null
  default?: string | null
  options: { value: string; label: LocalizedName }[]
  /** Never set for a secret: only `hasValue` says whether one is stored. */
  value?: string | null
  hasValue: boolean
}

export interface PluginSettingsSection {
  pluginId: string
  pluginName: LocalizedName
  fields: PluginSettingField[]
}
