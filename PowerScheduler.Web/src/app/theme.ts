import { createTheme, type MantineColorsTuple } from '@mantine/core'

// Blue accent: shade 5 (#3B82F6) on dark, shade 6 (#2F6FE0) on light.
const azure: MantineColorsTuple = [
  '#EAF2FF',
  '#D3E3FF',
  '#A8C8FF',
  '#7DACFF',
  '#5B97FA',
  '#3B82F6',
  '#2F6FE0',
  '#2559B8',
  '#1C4490',
  '#143068',
]

// Neutral near-black scale: 0 = text, 2 = secondary text, 6/7/8 = stepped surfaces, 9 = canvas.
const dark: MantineColorsTuple = [
  '#F5F5F5',
  '#C4C4C4',
  '#8F8F8F',
  '#6B6B6B',
  '#4A4A4A',
  '#333333',
  '#2A2A2A',
  '#222222',
  '#1A1A1A',
  '#0D0D0D',
]

export const theme = createTheme({
  primaryColor: 'azure',
  primaryShade: { light: 6, dark: 5 },
  colors: { azure, dark },
  fontFamily: '"Geist Variable", system-ui, -apple-system, "Segoe UI", sans-serif',
  fontFamilyMonospace: '"Geist Mono Variable", ui-monospace, "Cascadia Mono", monospace',
  headings: { fontFamily: '"Bricolage Grotesque Variable", "Geist Variable", system-ui, sans-serif', fontWeight: '700' },
  defaultRadius: 'md',
  radius: { xs: '6px', sm: '10px', md: '14px', lg: '20px', xl: '24px' },
  components: {
    Card: { defaultProps: { radius: 'lg' } },
    Paper: { defaultProps: { radius: 'lg' } },
    Modal: { defaultProps: { radius: 'lg', overlayProps: { backgroundOpacity: 0.6, blur: 4 } } },
    Drawer: { defaultProps: { radius: 'lg', overlayProps: { backgroundOpacity: 0.5, blur: 3 } } },
    Menu: { defaultProps: { radius: 'md' } },
    Badge: { defaultProps: { radius: 'xl' } },
    Button: { defaultProps: { radius: 'md' } },
    SegmentedControl: { defaultProps: { radius: 'xl' } },
    Pagination: { defaultProps: { radius: 'xl' } },
  },
})
