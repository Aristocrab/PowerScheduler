import { Select, type SelectProps } from '@mantine/core'
import { useRegions } from './regions'

type Props = Omit<SelectProps, 'data'>

export function RegionSelect(props: Props) {
  const regions = useRegions()
  return <Select searchable data={(regions.data ?? []).map((r) => ({ value: r.id, label: r.name }))} {...props} />
}
