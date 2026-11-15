// Wire types of the PowerScheduler WebApi. NodaTime values arrive as strings,
// enums as their names (JsonStringEnumConverter). Parse them only in `shared/time`.

export type Iso = string // Instant, e.g. 2026-11-15T11:45:14.2339Z
export type IsoDate = string // LocalDate, e.g. 2026-11-15
export type DurationString = string // NodaTime Duration, e.g. 1:30:00 (H:mm:ss, hours may exceed 24)

export type UserRole = 'Moderator' | 'Admin'
export type ConsumerPriority = 'Low' | 'Normal' | 'High' | 'Critical'
export type ScheduleStatus = 'Draft' | 'Published'
export type CalculationStatus = 'Pending' | 'Running' | 'Succeeded' | 'Failed'
export type ScheduleConstraintKind = 'MaxOutageDuration' | 'MinGapBetweenOutages' | 'MaxConcurrentLoad'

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
  publishedScheduleCount: number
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

export interface Factor {
  id: string
  key: string
  displayName: string
  weight: { value: number; enabled: boolean; updatedAt: Iso }
}
export interface PublicHoliday {
  id: string
  date: IsoDate
  name: string
  regionId?: string | null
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
export interface ScheduleConstraint {
  id: string
  kind: ScheduleConstraintKind
  queueId?: string | null
  gridSectorId?: string | null
  durationLimit?: DurationString | null
  loadLimitMw?: number | null
}
export interface ConstraintViolation {
  constraintId: string
  kind: ScheduleConstraintKind
  message: string
}
export interface ScheduleDetails extends Schedule {
  slots: ScheduleSlot[]
  constraints: ScheduleConstraint[]
  violations: ConstraintViolation[]
}

export interface Solver {
  key: string
  displayName: string
  enabled: boolean
}
export interface Calculation {
  id: string
  scheduleId: string
  solverKey: string
  slotLength: DurationString
  outageSlotsPerQueue: number
  maxConcurrentQueues: number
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
  name: string
  version: string
  enabled: boolean
  loaded: boolean
  loadError?: string | null
  factorKeys: string[]
  solverKeys: string[]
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
