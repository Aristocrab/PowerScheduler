import type { ReactNode } from 'react'

interface Props {
  /** Mantine colour name; `gray` renders as neutral dimmed text. */
  color?: 'gray' | 'green' | 'azure' | 'red' | 'yellow'
  children: ReactNode
}

/** Status as coloured text with a small dot: no pill background. */
export function StatusText({ color = 'gray', children }: Props) {
  const neutral = color === 'gray'
  return (
    <span style={{ display: 'inline-flex', alignItems: 'center', gap: 7, whiteSpace: 'nowrap' }}>
      <span
        aria-hidden
        style={{ width: 6, height: 6, borderRadius: '50%', background: `var(--mantine-color-${color}-5)` }}
      />
      <span
        style={{
          fontSize: 'var(--mantine-font-size-sm)',
          color: neutral ? 'var(--mantine-color-dimmed)' : `var(--mantine-color-${color}-4)`,
        }}
      >
        {children}
      </span>
    </span>
  )
}
