import { createTheme, type MantineColorsTuple } from '@mantine/core'

// Burnt-orange "ember" accent: shade 5 (#FF5A1F) on dark, shade 6 (#E8461E) on light.
const ember: MantineColorsTuple = [
  '#FFF1EB',
  '#FFDCCF',
  '#FFB89E',
  '#FF9370',
  '#FF7647',
  '#FF5A1F',
  '#E8461E',
  '#C4361A',
  '#9E2B16',
  '#7A2012',
]

// Warm charcoal scale; index 0 = text, 2 = dimmed labels, 9 = near-black.
const dark: MantineColorsTuple = [
  '#EDEDED',
  '#BDB8B3',
  '#8A8580',
  '#6E6964',
  '#4A4542',
  '#35312F',
  '#2A2725',
  '#242120',
  '#1E1C1B',
  '#121212',
]

export const theme = createTheme({
  primaryColor: 'ember',
  primaryShade: { light: 6, dark: 5 },
  colors: { ember, dark },
  fontFamily: '"Geist Variable", system-ui, -apple-system, "Segoe UI", sans-serif',
  fontFamilyMonospace: '"Geist Mono Variable", ui-monospace, "Cascadia Mono", monospace',
  headings: { fontFamily: '"Geist Variable", system-ui, sans-serif', fontWeight: '400' },
  defaultRadius: 'md',
  radius: { xs: '4px', sm: '6px', md: '8px', lg: '14px', xl: '18px' },
  components: {
    Card: { defaultProps: { radius: 'lg' } },
    Paper: { defaultProps: { radius: 'lg' } },
    Modal: { defaultProps: { radius: 'lg', overlayProps: { backgroundOpacity: 0.55, blur: 6 } } },
    Drawer: { defaultProps: { radius: 'lg', overlayProps: { backgroundOpacity: 0.45, blur: 4 } } },
    Menu: { defaultProps: { radius: 'md' } },
    Badge: { defaultProps: { radius: 'xl' } },
    Button: { defaultProps: { radius: 'md' } },
  },
})
