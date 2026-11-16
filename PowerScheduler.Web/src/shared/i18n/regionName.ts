import { useTranslation } from 'react-i18next'

/** English names of the fixed regions, by ISO 3166-2:UA code. The backend stores the Ukrainian names. */
const EN: Record<string, string> = {
  'UA-05': 'Vinnytsia Oblast',
  'UA-07': 'Volyn Oblast',
  'UA-09': 'Luhansk Oblast',
  'UA-12': 'Dnipropetrovsk Oblast',
  'UA-14': 'Donetsk Oblast',
  'UA-18': 'Zhytomyr Oblast',
  'UA-21': 'Zakarpattia Oblast',
  'UA-23': 'Zaporizhzhia Oblast',
  'UA-26': 'Ivano-Frankivsk Oblast',
  'UA-30': 'Kyiv City',
  'UA-32': 'Kyiv Oblast',
  'UA-35': 'Kirovohrad Oblast',
  'UA-40': 'Sevastopol',
  'UA-43': 'Autonomous Republic of Crimea',
  'UA-46': 'Lviv Oblast',
  'UA-48': 'Mykolaiv Oblast',
  'UA-51': 'Odesa Oblast',
  'UA-53': 'Poltava Oblast',
  'UA-56': 'Rivne Oblast',
  'UA-59': 'Sumy Oblast',
  'UA-61': 'Ternopil Oblast',
  'UA-63': 'Kharkiv Oblast',
  'UA-65': 'Kherson Oblast',
  'UA-68': 'Khmelnytskyi Oblast',
  'UA-71': 'Cherkasy Oblast',
  'UA-74': 'Chernihiv Oblast',
  'UA-77': 'Chernivtsi Oblast',
}

/** The region name for the interface language; unknown codes keep the name from the backend. */
export function regionLabel(region: { name: string; code: string }, language: string): string {
  if (language !== 'en') return region.name
  return EN[region.code.trim().toUpperCase().replace('_', '-')] ?? region.name
}

export function useRegionLabel(): (region: { name: string; code: string }) => string {
  const { i18n } = useTranslation()
  return (region) => regionLabel(region, i18n.language)
}
