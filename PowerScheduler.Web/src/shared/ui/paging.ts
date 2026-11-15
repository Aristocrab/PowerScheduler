import { useSearchParams } from 'react-router'

export const PAGE_SIZE = 20

/** Page number kept in the URL (`?page=2`) so lists survive reloads and back navigation. */
export function usePageParam(): [number, (page: number) => void] {
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Number(params.get('page')) || 1)
  const setPage = (next: number) => {
    const copy = new URLSearchParams(params)
    if (next <= 1) copy.delete('page')
    else copy.set('page', String(next))
    setParams(copy, { replace: true })
  }
  return [page, setPage]
}
