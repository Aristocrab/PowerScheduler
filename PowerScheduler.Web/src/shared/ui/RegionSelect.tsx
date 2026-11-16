import { Select, type SelectProps } from '@mantine/core'
import { useRegionLabel } from '@/shared/i18n/regionName'
import { useRegions } from './regions'

type Props = Omit<SelectProps, 'data'>

export function RegionSelect(props: Props) {
  const regions = useRegions()
  const label = useRegionLabel()
  return <Select searchable data={(regions.data ?? []).map((r) => ({ value: r.id, label: label(r) }))} {...props} />
}
